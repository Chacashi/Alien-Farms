using AlienFarms.Animals;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Items;
using AlienFarms.Player;
using AlienFarms.Zones;
using UnityEngine;

namespace AlienFarms.Match
{
    /// <summary>
    /// Scene composition root of the match: owns the phase state machine, score and timer, and bridges them to the
    /// players (via <see cref="PlayerJoinCoordinator"/>) and the animals (via <see cref="AnimalSpawner"/>).
    /// The score (sum of each captured animal's points) mirrors zone occupancy from <see cref="GameEvents.OnAnimalCaptured"/> / <see cref="GameEvents.OnAnimalLeftZone"/>
    /// while playing; outside Playing it is frozen (<see cref="CaptureRules.TracksScore"/>), so the result published on
    /// entering Results is also the final <see cref="GetScore"/> and what the online score board replicates.
    /// The players come from an <see cref="IPlayerRoster"/>: the serialized coordinator unless another one is bound
    /// with <see cref="Bind"/> before Start.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchManager : MonoBehaviour, IMatchContext
    {
        private const int RequiredPlayers = 2;

        [Header("Config")]
        [SerializeField, Tooltip("Round timing.")]
        private MatchSettings _settings;

        [Header("References")]
        [SerializeField, Tooltip("Local join coordinator (player registry, respawn, freeze); default roster unless another one is bound.")]
        private PlayerJoinCoordinator _players;

        [SerializeField, Tooltip("Animal spawner (population reset between rounds).")]
        private AnimalSpawner _spawner;

        [SerializeField, Tooltip("Random obstacle layout of the Animal Zone (rolled on each new round).")]
        private ObstacleField _obstacles;

        [SerializeField, Tooltip("Optional: stun bomb spawner (bombs cleared between rounds).")]
        private BombSpawner _bombs;

        private MatchStateMachine _machine;
        private MatchScore _score;
        private MatchTimer _timer;
        private IPlayerRoster _roster;
        private bool _suspended;
        private bool _started;
        private bool _forfeitOnPlayerMissing;
        private PlayerId _forfeitWinner;

        public MatchPhase CurrentPhase => _machine != null ? _machine.CurrentPhase : MatchPhase.None;

        /// <summary>Seconds left in the round (0 before Awake).</summary>
        public float RemainingTime => _timer != null ? _timer.Remaining : 0f;

        /// <summary>True while the state machine is not ticked (see <see cref="SetSuspended"/>).</summary>
        public bool IsSuspended => _suspended;

        /// <summary>
        /// Results with its input delay elapsed, suspended or not and with a player missing or not: the results menu is
        /// routed on it, so a suspended host still gets "back to menu". The rematch itself uses <see cref="IsRematchReady"/>.
        /// </summary>
        public bool IsResultsInputReady => _machine != null && _machine.IsResultsInputReady;

        /// <summary>True when <see cref="RequestRematch"/> would start a new round now (never while suspended).</summary>
        public bool IsRematchReady => _machine != null && MatchSuspendRules.AllowsRematch(_suspended, _machine.IsRematchReady);

        /// <summary>Round timing this match uses (also read by replicas that only mirror the match).</summary>
        public MatchSettings Settings => _settings;

        /// <summary>Configure the match before Start, or update the settings of a disabled replica.</summary>
        public void UseSettings(MatchSettings settings)
        {
            if (settings == null || _settings == settings)
            {
                return;
            }

            if (_started)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] Cannot change settings after authority started on '{name}'.", this);
                return;
            }

            _settings = settings;
            _timer?.Reset(settings.MatchDuration);
        }

        int IMatchContext.JoinedPlayerCount => _roster != null ? _roster.JoinedCount : 0;

        MatchTimer IMatchContext.Timer => _timer;

        MatchScore IMatchContext.Score => _score;

        /// <summary>True when a player missing during Playing ends the round as a forfeit (online; see <see cref="SetForfeitOnPlayerMissing"/>).</summary>
        public bool ForfeitOnPlayerMissing => _forfeitOnPlayerMissing;

        /// <summary>Winner of the current round by forfeit; <see cref="PlayerId.None"/> unless it ended that way (cleared by the next reset).</summary>
        public PlayerId ForfeitWinner => _forfeitWinner;

        private void Awake()
        {
            // A new match scene starts with empty pens: the snapshot may hold a previous session's counts (statics
            // survive scene loads and online shutdown/re-host without leaving Play Mode).
            GameEvents.ClearPenInventory();

            if (_settings == null || _spawner == null)
            {
                Debug.LogError($"[{nameof(MatchManager)}] Missing settings or spawner on '{name}'; match disabled.", this);
                enabled = false;
                return;
            }

            // A roster bound before Awake wins. Unity null check before boxing to the interface.
            if (_roster == null && _players != null)
            {
                _roster = _players;
            }

            _score = new MatchScore();
            _timer = new MatchTimer(_settings.MatchDuration);
            _machine = new MatchStateMachine(this);
        }

        /// <summary>Replaces the player roster (e.g. the online one). Must be called before Start.</summary>
        public void Bind(IPlayerRoster roster)
        {
            if (_started)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] Roster bound on '{name}' after the match started; bind it before Start.", this);
            }

            _roster = roster;
        }

        /// <summary>
        /// Enables the forfeit rule (online): a player missing during Playing ends the round in Results won by the one who
        /// stayed, instead of aborting it. Set by the GameModeRouter in its Awake.
        /// </summary>
        public void SetForfeitOnPlayerMissing(bool enabled)
        {
            _forfeitOnPlayerMissing = enabled;
        }

        bool IMatchContext.IsPlayerPresent(PlayerId id) => _roster != null && _roster.TryGetRig(id, out _);

        /// <summary>Ends the round in Results as a forfeit won by <paramref name="winner"/>. Only from Playing.</summary>
        public void EndByForfeit(PlayerId winner)
        {
            if (_machine == null || CurrentPhase != MatchPhase.Playing
                || (winner != PlayerId.Player1 && winner != PlayerId.Player2))
            {
                return;
            }

            // Read by ResultsState.Enter (and the online replica) during the transition below.
            _forfeitWinner = winner;
            ChangeState(MatchPhase.Results);
        }

        /// <summary>
        /// While suspended the state machine is not ticked (timer and countdown frozen); events still update the score
        /// while playing. Idempotent. Suspending in a <see cref="MatchSuspendRules.SuspendsIn"/> phase freezes the players'
        /// controls; resuming applies <see cref="MatchSuspendRules.OnResume"/> (controls back in Playing, countdown
        /// restarted in Countdown; with a player missing the state aborts on its next tick).
        /// </summary>
        public void SetSuspended(bool suspended)
        {
            if (_suspended == suspended)
            {
                return;
            }

            _suspended = suspended;
            MatchPhase phase = CurrentPhase;
            if (suspended)
            {
                if (MatchSuspendRules.SuspendsIn(phase))
                {
                    SetPlayerControlsEnabled(false);
                }

                return;
            }

            int joined = _roster != null ? _roster.JoinedCount : 0;
            switch (MatchSuspendRules.OnResume(phase, joined >= RequiredPlayers))
            {
                case MatchResumeAction.EnableControls:
                    SetPlayerControlsEnabled(true);
                    break;
                case MatchResumeAction.RestartCountdown:
                    RestartRound();
                    break;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnAnimalCaptured += HandleAnimalCaptured;
            GameEvents.OnAnimalLeftZone += HandleAnimalLeftZone;
        }

        private void OnDisable()
        {
            GameEvents.OnAnimalCaptured -= HandleAnimalCaptured;
            GameEvents.OnAnimalLeftZone -= HandleAnimalLeftZone;
        }

        private void Start()
        {
            _started = true;

            // Checked here, not in Awake, so a roster can be bound between both.
            if (_roster == null)
            {
                Debug.LogError($"[{nameof(MatchManager)}] No player roster on '{name}' (join coordinator missing and none bound); match disabled.", this);
                enabled = false;
                return;
            }

            // No ResetRound here: the spawner populates itself in its own Start (avoids a double spawn).
            ChangeState(MatchPhase.WaitingForPlayers);

            GameEvents.RaiseScoreChanged(PlayerId.Player1, 0);
            GameEvents.RaiseScoreChanged(PlayerId.Player2, 0);
            GameEvents.RaiseMatchTimeChanged(_timer.DisplaySeconds);
        }

        private void Update()
        {
            if (_suspended)
            {
                return;
            }

            _machine.Tick(Time.deltaTime);
        }

        /// <summary>Transition rules (event order, abort reset) live in <see cref="MatchStateMachine.ChangeState"/>.</summary>
        public void ChangeState(MatchPhase next)
        {
            if (_machine == null || !_machine.ChangeState(next))
            {
                Debug.LogError($"[{nameof(MatchManager)}] No state for phase {next}.", this);
            }
        }

        /// <summary>
        /// Restarts the current round from the countdown (Countdown.Enter resets the round with respawn). While waiting
        /// for players there is no round to restart, so the arena is just reset (respawn, new layout, animals).
        /// </summary>
        public void RestartRound()
        {
            // Disabled (online client: the server owns the match): nothing to restart here.
            if (_machine == null || !isActiveAndEnabled)
            {
                return;
            }

            if (CurrentPhase == MatchPhase.WaitingForPlayers)
            {
                ResetRound(true);
                return;
            }

            ChangeState(MatchPhase.Countdown);
        }

        /// <summary>Animals of <paramref name="type"/> inside <paramref name="playerId"/>'s pen this round.</summary>
        public int GetPenCount(PlayerId playerId, AnimalData type) => _score != null ? _score.GetCountByType(playerId, type) : 0;

        /// <summary>Asks the Results state for a rematch; it honors <see cref="MatchSettings.ResultsInputDelay"/> and needs both players.</summary>
        public void RequestRematch()
        {
            // Refused while suspended: a reconnecting player must not find the next round already running.
            if (isActiveAndEnabled && IsRematchReady)
            {
                _machine.OnConfirmPressed(PlayerId.None);
            }
        }

        /// <summary>Points in <paramref name="playerId"/>'s pen this round; frozen once the round is over (equals the published result).</summary>
        public int GetScore(PlayerId playerId) => _score != null ? _score.Get(playerId) : 0;

        public void ResetRound(bool respawnPlayers)
        {
            // A new round (or an abort) is never a forfeit until EndByForfeit says so.
            _forfeitWinner = PlayerId.None;

            if (respawnPlayers)
            {
                _roster.RespawnAll();

                // Must run after the respawn (slots with a player stay empty) and before the repopulation
                // (the spawner avoids active obstacles). Direct call, not an event, because the order matters.
                if (_obstacles != null)
                {
                    _obstacles.Regenerate();
                }
            }

            // Despawning captured animals raises OnAnimalLeftZone (ignored outside Playing); the reset below clears the
            // bookkeeping and publishes the empty pens, whatever the phase.
            _spawner.ResetPopulation();

            if (_bombs != null)
            {
                _bombs.ResetBombs();
            }

            _score.Reset();
            // Published regardless of phase: the HUD must show 0-0 for the new round.
            GameEvents.RaiseScoreChanged(PlayerId.Player1, 0);
            GameEvents.RaiseScoreChanged(PlayerId.Player2, 0);
            PublishEmptyPens();

            _timer.Reset(_settings.MatchDuration);
            GameEvents.RaiseMatchTimeChanged(_timer.DisplaySeconds);
        }

        public void SetPlayerControlsEnabled(bool enabled)
        {
            _roster?.SetControlsEnabled(enabled);
        }

        private void HandleAnimalCaptured(PlayerId zoneOwner, Animal animal)
        {
            if (_score == null || animal == null)
            {
                return;
            }

            // Outside Playing the round's bookkeeping is frozen: a late landing must not change the published result.
            if (_score.TryCapture(CurrentPhase, animal.State, zoneOwner, animal, animal.Points, animal.Data, out PlayerId movedFrom))
            {
                PublishScore(zoneOwner);
                PublishPenInventory(zoneOwner, animal.Data);
                if (movedFrom != PlayerId.None)
                {
                    PublishScore(movedFrom);
                    PublishPenInventory(movedFrom, animal.Data);
                }
            }
        }

        private void HandleAnimalLeftZone(PlayerId zoneOwner, Animal animal)
        {
            if (_score != null && _score.TryRelease(CurrentPhase, zoneOwner, animal))
            {
                PublishScore(zoneOwner);
                PublishPenInventory(zoneOwner, animal != null ? animal.Data : null);
            }
        }

        /// <summary>Every type of both pens at 0 (after the bookkeeping reset; listeners skip types they never saw).</summary>
        private void PublishEmptyPens()
        {
            int types = _spawner.TypeCount;
            for (int i = 0; i < types; i++)
            {
                GameEvents.RaisePenInventoryChanged(PlayerId.Player1, i, 0);
                GameEvents.RaisePenInventoryChanged(PlayerId.Player2, i, 0);
            }
        }

        /// <summary>
        /// Pen contents follow the same bookkeeping as the score (frozen outside Playing). The type index is the animal's position
        /// in the spawn settings' entries (<see cref="AnimalSpawner.TryGetTypeIndex"/>).
        /// </summary>
        private void PublishPenInventory(PlayerId playerId, AnimalData type)
        {
            if (type != null && _spawner.TryGetTypeIndex(type, out int typeIndex))
            {
                GameEvents.RaisePenInventoryChanged(playerId, typeIndex, _score.GetCountByType(playerId, type));
            }
        }

        private void PublishScore(PlayerId playerId)
        {
            if (CaptureRules.PublishesScore(CurrentPhase))
            {
                GameEvents.RaiseScoreChanged(playerId, _score.Get(playerId));
            }
        }

        private void OnValidate()
        {
            if (_settings == null)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] Missing MatchSettings on '{name}'.", this);
            }

            if (_players == null)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] Missing PlayerJoinCoordinator on '{name}'.", this);
            }

            if (_spawner == null)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] Missing AnimalSpawner on '{name}'.", this);
            }

            if (_obstacles == null)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] No ObstacleField on '{name}'; the obstacle layout never changes between rounds.", this);
            }

            if (_bombs == null)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] No BombSpawner on '{name}'; bombs are not cleared between rounds.", this);
            }
        }
    }
}
