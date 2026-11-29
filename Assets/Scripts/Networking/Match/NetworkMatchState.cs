using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Match;
using AlienFarms.Networking.Session;
using AlienFarms.Zones;
using Unity.Netcode;
using UnityEngine;

namespace AlienFarms.Networking.Match
{
    /// <summary>
    /// Replicated match state, on the in-scene MatchNetwork object (inert in local mode: never spawned).
    /// <list type="bullet">
    /// <item>Server: follows the MatchManager through its GameEvents and writes phase, countdown / round end times
    /// (server time), the published score board, the forfeit winner (the result's end reason) and the obstacle layout.</item>
    /// <item>Pure clients: derive and raise the same GameEvents the server's match raises (phase, countdown ticks and
    /// GO, the 1 Hz round time, scores, and the match result from Phase == Results + score board + forfeit winner), and apply the
    /// obstacle layout. The timer costs no messages: seconds are derived from <c>RoundEndTime</c>.</item>
    /// <item>Suspension (reconnection grace): the server freezes the round clock (<see cref="ServerFreezeClock"/>) and
    /// clients show the frozen seconds; <see cref="ServerResumeClock"/> rewrites <c>RoundEndTime</c> in the same tick.</item>
    /// </list>
    /// Clients process the values in Update, after every variable of the tick has been applied, so a phase change and
    /// the scores it depends on are always seen together.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetworkMatchState : NetworkBehaviour
    {
        // A drift of the server's round timer from the replicated end time beyond this is re-sent (s).
        private const double RoundEndResyncThreshold = 0.1d;

        /// <summary>Value of <c>_frozenRemaining</c> while the round clock runs.</summary>
        public const float ClockRunning = -1f;

        [Header("References")]
        [SerializeField, Tooltip("Match (runs on the server; its settings supply the round duration and GO display).")]
        private MatchManager _match;

        [SerializeField, Tooltip("Obstacle layout of the Animal Zone (captured on the server, applied on clients).")]
        private ObstacleField _obstacles;

        [SerializeField, Tooltip("Gameplay rules shared with clients that join directly into the match.")]
        private MatchRulesBootstrap _rulesBootstrap;

        private readonly NetworkVariable<MatchPhase> _phase = new NetworkVariable<MatchPhase>(
            MatchPhase.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<double> _countdownEndTime = new NetworkVariable<double>(
            0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<double> _roundEndTime = new NetworkVariable<double>(
            0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<ScoreBoard> _scoreBoard = new NetworkVariable<ScoreBoard>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Round seconds left while the match is suspended (reconnection grace); ClockRunning (-1) while it runs.
        private readonly NetworkVariable<float> _frozenRemaining = new NetworkVariable<float>(
            ClockRunning, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Winner of a round that ended by forfeit (the rival left during Playing); None for a round decided by the score.
        // Written with the phase, so clients build the same result (MatchEndReason) the server's match raised.
        private readonly NetworkVariable<PlayerId> _forfeitWinner = new NetworkVariable<PlayerId>(
            PlayerId.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<ObstacleLayoutState> _obstacleLayout = new NetworkVariable<ObstacleLayoutState>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<float> _roundDuration = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // As in the lobby, revision zero denotes an unpublished selection. Match rules stay fixed across rematches.
        private readonly NetworkVariable<LobbyConfigState> _matchRules = new NetworkVariable<LobbyConfigState>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private ObstaclePlacement[] _layoutBuffer;
        private bool _layoutCheckPending;
        private bool _warnedLayoutCapacity;

        // Pure client: what was last raised.
        private MatchPhase _appliedPhase = MatchPhase.None;
        private int _appliedScore1;
        private int _appliedScore2;
        private int _shownCountdown;
        private int _shownTime;
        private bool _resultPending;
        private bool _layoutDirty;
        private LobbyConfigState _appliedRules;

        public MatchPhase Phase => _phase.Value;

        public double RoundEndTime => _roundEndTime.Value;

        public ScoreBoard Scores => _scoreBoard.Value;

        /// <summary>Winner by forfeit of the round in Results; <see cref="PlayerId.None"/> when the score decided it.</summary>
        public PlayerId ForfeitWinner => _forfeitWinner.Value;

        /// <summary>True while the round clock is frozen (<see cref="ServerFreezeClock"/>).</summary>
        public bool IsClockFrozen => _frozenRemaining.Value >= 0f;

        /// <summary>Frozen round seconds left, or <see cref="ClockRunning"/> while the clock runs.</summary>
        public float FrozenRemaining => _frozenRemaining.Value;

        private bool IsServerSpawned => IsSpawned && IsServer;

        private bool IsPureClientSpawned => IsSpawned && !IsServer;

        private MatchSettings Settings => _match != null ? _match.Settings : null;

        private double ServerNow => NetworkManager.ServerTime.Time;

        private void Awake()
        {
            int slots = _obstacles != null ? _obstacles.SlotCount : 0;
            _layoutBuffer = new ObstaclePlacement[slots];
        }

        private void OnEnable()
        {
            // Subscribed in every mode; handlers only act on a spawned server (clients raise these themselves).
            GameEvents.OnMatchPhaseChanged += HandleMatchPhaseChanged;
            GameEvents.OnScoreChanged += HandleScoreChanged;
            GameEvents.OnMatchTimeChanged += HandleMatchTimeChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnMatchPhaseChanged -= HandleMatchPhaseChanged;
            GameEvents.OnScoreChanged -= HandleScoreChanged;
            GameEvents.OnMatchTimeChanged -= HandleMatchTimeChanged;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                ServerWriteSnapshot();
                return;
            }

            _appliedPhase = MatchPhase.None;
            _appliedScore1 = int.MinValue;
            _appliedScore2 = int.MinValue;
            _shownCountdown = int.MinValue;
            _shownTime = int.MinValue;
            _resultPending = false;
            _layoutDirty = true;
            _appliedRules = default;
            _obstacleLayout.OnValueChanged += HandleObstacleLayoutChanged;
        }

        public override void OnNetworkDespawn()
        {
            if (!IsServer)
            {
                _obstacleLayout.OnValueChanged -= HandleObstacleLayoutChanged;
            }
        }

        private void Update()
        {
            if (IsPureClientSpawned)
            {
                PumpClient();
            }
        }

        private void LateUpdate()
        {
            // After the match's Update: a new round regenerated its layout in the same frame as the phase change.
            if (_layoutCheckPending && IsServerSpawned)
            {
                _layoutCheckPending = false;
                ServerPushLayout();
            }
        }

        #region Server

        public void ServerNotifyBombSpawned()
        {
            if (IsServerSpawned)
            {
                BombSpawnedRpc();
            }
        }

        // The match object is observed even when the new bomb is outside a client's interest area.
        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Server)]
        private void BombSpawnedRpc()
        {
            GameEvents.RaiseBombSpawned();
        }

        /// <summary>
        /// Server: freezes the round clock every instance shows at the match's remaining time (the match is suspended by
        /// a reconnection grace, so its own timer is not ticking). Idempotent: a second freeze keeps the first value.
        /// </summary>
        public void ServerFreezeClock()
        {
            if (!IsServerSpawned || _match == null || IsClockFrozen)
            {
                return;
            }

            _frozenRemaining.Value = Mathf.Max(0f, _match.RemainingTime);
        }

        /// <summary>
        /// Server: lets the round clock run again from where it froze. The end time is rewritten from the remaining time
        /// in the same tick as the unfreeze, so clients never count down from the stale end time. No-op when not frozen.
        /// </summary>
        public void ServerResumeClock()
        {
            if (!IsServerSpawned || !IsClockFrozen)
            {
                return;
            }

            if (_match != null)
            {
                _roundEndTime.Value = ServerNow + _match.RemainingTime;
            }

            _frozenRemaining.Value = ClockRunning;
        }

        /// <summary>Everything the match did before this object spawned (initial phase, scores, layout).</summary>
        private void ServerWriteSnapshot()
        {
            if (_match == null)
            {
                Debug.LogError($"[{nameof(NetworkMatchState)}] Missing MatchManager on '{name}'; the match is not replicated.", this);
                return;
            }

            MatchPhase phase = _match.CurrentPhase;
            double now = ServerNow;
            MatchSettings settings = Settings;
            _roundDuration.Value = settings != null ? settings.MatchDuration : 0f;
            _matchRules.Value = _rulesBootstrap != null
                && _rulesBootstrap.TryGetAppliedRules(out int mapIndex, out int modeIndex)
                && (uint)mapIndex <= byte.MaxValue && (uint)modeIndex <= byte.MaxValue
                ? new LobbyConfigState((byte)mapIndex, (byte)modeIndex, 1)
                : default;
            _countdownEndTime.Value = phase == MatchPhase.Countdown && settings != null ? now + settings.CountdownSeconds : 0d;
            _roundEndTime.Value = now + _match.RemainingTime;
            _frozenRemaining.Value = _match.IsSuspended ? Mathf.Max(0f, _match.RemainingTime) : ClockRunning;

            // The HUD only shows scores published while playing (and the final ones on the results screen). The match's
            // score is frozen outside Playing, so in Results it is exactly the published result.
            bool published = phase == MatchPhase.Playing || phase == MatchPhase.Results;
            _scoreBoard.Value = published
                ? new ScoreBoard(_match.GetScore(PlayerId.Player1), _match.GetScore(PlayerId.Player2))
                : default;
            _forfeitWinner.Value = phase == MatchPhase.Results ? _match.ForfeitWinner : PlayerId.None;
            _phase.Value = phase;
            ServerPushLayout();
        }

        private void HandleMatchPhaseChanged(MatchPhase previous, MatchPhase current)
        {
            if (!IsServerSpawned)
            {
                return;
            }

            double now = ServerNow;
            if (current == MatchPhase.Countdown)
            {
                MatchSettings settings = Settings;
                _countdownEndTime.Value = now + (settings != null ? settings.CountdownSeconds : 0);
            }
            else if (current == MatchPhase.Playing && _match != null)
            {
                _roundEndTime.Value = now + _match.RemainingTime;
                if (!_match.IsSuspended)
                {
                    _frozenRemaining.Value = ClockRunning;
                }
            }

            // The match sets its forfeit winner before entering Results, so it is already known here.
            _forfeitWinner.Value = current == MatchPhase.Results && _match != null ? _match.ForfeitWinner : PlayerId.None;
            _phase.Value = current;
            _layoutCheckPending = true;
        }

        private void HandleScoreChanged(PlayerId playerId, int score)
        {
            if (IsServerSpawned)
            {
                _scoreBoard.Value = _scoreBoard.Value.With(playerId, score);
            }
        }

        /// <summary>1 Hz while playing: re-sends the end time only if the server's timer drifted from it.</summary>
        private void HandleMatchTimeChanged(int secondsLeft)
        {
            if (!IsServerSpawned || _match == null || _match.CurrentPhase != MatchPhase.Playing)
            {
                return;
            }

            double end = ServerNow + _match.RemainingTime;
            double drift = end - _roundEndTime.Value;
            if (drift > RoundEndResyncThreshold || drift < -RoundEndResyncThreshold)
            {
                _roundEndTime.Value = end;
            }
        }

        private void ServerPushLayout()
        {
            if (_obstacles == null || _layoutBuffer == null)
            {
                return;
            }

            int count = _obstacles.CaptureLayout(_layoutBuffer);
            if (count <= 0)
            {
                return;
            }

            if (count > ObstacleLayoutState.Capacity && !_warnedLayoutCapacity)
            {
                _warnedLayoutCapacity = true;
                Debug.LogError($"[{nameof(NetworkMatchState)}] {count} obstacle slots exceed the replicated capacity of {ObstacleLayoutState.Capacity}; extra slots stay empty on clients.", this);
            }

            ObstacleLayoutState layout = ObstacleLayoutState.FromPlacements(_layoutBuffer, count);
            if (!layout.Equals(_obstacleLayout.Value))
            {
                _obstacleLayout.Value = layout;
            }
        }

        #endregion

        #region Client

        private void HandleObstacleLayoutChanged(ObstacleLayoutState previous, ObstacleLayoutState current)
        {
            _layoutDirty = true;
        }

        /// <summary>Raises the match GameEvents in the server's order: GO, phase, scores, round time, countdown, result.</summary>
        private void PumpClient()
        {
            LobbyConfigState rules = _matchRules.Value;
            if (rules.Revision != 0 && !rules.Equals(_appliedRules) && _rulesBootstrap != null)
            {
                _rulesBootstrap.ApplyReplicatedRules(rules.Map, rules.Mode);
                _appliedRules = rules;
                // The variant lookup may have changed even if the layout payload arrived earlier.
                _layoutDirty = true;
            }

            MatchPhase phase = _phase.Value;
            if (phase != _appliedPhase)
            {
                MatchPhase previous = _appliedPhase;
                _appliedPhase = phase;

                if (previous == MatchPhase.Countdown && phase == MatchPhase.Playing)
                {
                    MatchSettings settings = Settings;
                    GameEvents.RaiseCountdownFinished(settings != null ? settings.GoMessageDuration : 0f);
                }

                GameEvents.RaiseMatchPhaseChanged(previous, phase);
                _shownCountdown = int.MinValue;
                _shownTime = int.MinValue;
                _resultPending = phase == MatchPhase.Results;
            }

            ScoreBoard scores = _scoreBoard.Value;
            if (scores.Player1 != _appliedScore1)
            {
                _appliedScore1 = scores.Player1;
                GameEvents.RaiseScoreChanged(PlayerId.Player1, scores.Player1);
            }

            if (scores.Player2 != _appliedScore2)
            {
                _appliedScore2 = scores.Player2;
                GameEvents.RaiseScoreChanged(PlayerId.Player2, scores.Player2);
            }

            double now = ServerNow;
            int time = MatchClock.DisplaySeconds(phase, _roundEndTime.Value, now, _roundDuration.Value, _frozenRemaining.Value);
            if (time != _shownTime)
            {
                _shownTime = time;
                GameEvents.RaiseMatchTimeChanged(time);
            }

            // Frozen (reconnection grace): keep the number already shown, as the host's suspended countdown does.
            if (MatchClock.TicksCountdown(phase, _frozenRemaining.Value))
            {
                int countdown = MatchClock.CountdownSecondsLeft(_countdownEndTime.Value, now);
                if (countdown != _shownCountdown)
                {
                    _shownCountdown = countdown;
                    GameEvents.RaiseCountdownTick(countdown);
                }
            }

            if (_resultPending)
            {
                _resultPending = false;
                GameEvents.RaiseMatchEnded(MatchResultRules.Resolve(scores.ToResult(), _forfeitWinner.Value));
            }

            if (_layoutDirty)
            {
                ApplyLayout();
            }
        }

        private void ApplyLayout()
        {
            if (_obstacles == null || _layoutBuffer == null)
            {
                _layoutDirty = false;
                return;
            }

            ObstacleLayoutState layout = _obstacleLayout.Value;
            if (layout.Count == 0)
            {
                // Nothing replicated yet.
                _layoutDirty = false;
                return;
            }

            for (int i = 0; i < _layoutBuffer.Length; i++)
            {
                _layoutBuffer[i].Clear();
            }

            layout.CopyTo(_layoutBuffer);

            // False until the field initialized (Awake): kept dirty and retried next frame.
            _layoutDirty = !_obstacles.ApplyLayout(_layoutBuffer);
        }

        #endregion

        private void OnValidate()
        {
            if (_match == null)
            {
                Debug.LogWarning($"[{nameof(NetworkMatchState)}] Missing MatchManager on '{name}'.", this);
            }

            if (_obstacles == null)
            {
                Debug.LogWarning($"[{nameof(NetworkMatchState)}] Missing ObstacleField on '{name}'; the obstacle layout is not replicated.", this);
            }
        }
    }
}
