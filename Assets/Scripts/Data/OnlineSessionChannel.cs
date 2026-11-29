using System;
using System.Collections.Generic;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    /// <summary>
    /// Runtime channel between the online menu (requests, views) and the session service on the NetworkRoot (state).
    /// The menu only calls the <c>Request*</c> methods and reads the state; the service listens to the requests and is the
    /// only writer. Primitive data only, so it lives in the runtime assembly and the menu never references networking.
    /// Nothing is serialized: state from a previous play session is discarded through a generation counter.
    /// </summary>
    [CreateAssetMenu(fileName = "OnlineSessionChannel", menuName = "Alien Farms/Networking/Online Session Channel (Runtime)")]
    public sealed class OnlineSessionChannel : ScriptableObject
    {
        /// <summary>Two players.</summary>
        public const int MaxParticipants = 2;

        /// <summary>PlayerPrefs key of the name typed by the player on this device (local convenience only).</summary>
        [Obsolete("Only used for migration to Cloud Save.")]
        public const string DisplayNamePrefsKey = "AlienFarms.Online.DisplayName";

        private static int s_generation;

        [NonSerialized] private readonly OnlineParticipant[] _participants = new OnlineParticipant[MaxParticipants];
        [NonSerialized] private int _generation = -1;
        [NonSerialized] private OnlineSessionStatus _status;
        [NonSerialized] private string _code;
        [NonSerialized] private bool _isHost;
        [NonSerialized] private string _localPlayerId;
        [NonSerialized] private string _localPlayerName;
        [NonSerialized] private string _lastErrorKey;
        [NonSerialized] private int _participantCount;
        [NonSerialized] private string _rejoinCode;
        [NonSerialized] private double _rejoinExpiresAt;
        [NonSerialized] private bool _isRejoining;
        [NonSerialized] private string _displayName;
        [NonSerialized] private string _avatarId;

        [NonSerialized] private string _roomName;
        [NonSerialized] private bool _isPublic;
        [NonSerialized] private int _maxPlayers;
        [NonSerialized] private readonly HashSet<string> _kickedSessions = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Raised after any state change (status, code, participants, error).</summary>
        public event Action Changed;

        /// <summary>Service side: sign in to Unity Gaming Services.</summary>
        public event Action SignInRequested;

        /// <summary>Service side: create a session (this machine hosts).</summary>
        public event Action CreateRequested;
        public event Action<OnlineRoomOptions> CreateWithOptionsRequested;
        public event Action<string> JoinByIdRequested;

        /// <summary>Service side: join the session with the given (normalized) code.</summary>
        public event Action<string> JoinRequested;

        /// <summary>Service side: leave the current session.</summary>
        public event Action LeaveRequested;

        /// <summary>Service side: reconnect to the session of the current rejoin offer (<see cref="RejoinCode"/>).</summary>
        public event Action RejoinRequested;

        /// <summary>Service side: the player gave up the rejoin offer (left the online hub), so it is dropped.</summary>
        public event Action DeclineRejoinRequested;

        public OnlineSessionStatus Status => IsCurrent ? _status : OnlineSessionStatus.SignedOut;

        /// <summary>True while the current join is a reconnection attempt.</summary>
        public bool IsRejoining => IsCurrent && _isRejoining;

        /// <summary>Join code of the current session (null when in none).</summary>
        public string Code => IsCurrent ? _code : null;

        /// <summary>True when this machine created the current session.</summary>
        public bool IsHost => IsCurrent && _isHost;

        /// <summary>Unity Authentication id of this machine (null when signed out).</summary>
        public string LocalPlayerId => IsCurrent ? _localPlayerId : null;

        /// <summary>
        /// Name this machine goes by when the player typed none (the generated UGS name, else the tagged fallback),
        /// published by the service after the sign-in; null when signed out. The hub shows <see cref="DisplayName"/> first.
        /// </summary>
        public string LocalPlayerName => IsCurrent ? _localPlayerName : null;

        /// <summary>Localization key of the last failure (<see cref="OnlineSessionErrorKeys"/>), null when none.</summary>
        public string LastErrorKey => IsCurrent ? _lastErrorKey : null;

        public bool HasError => !string.IsNullOrEmpty(LastErrorKey);

        public int ParticipantCount => IsCurrent ? _participantCount : 0;

        /// <summary>
        /// True while this machine holds a reconnection offer (its connection dropped during a match). The offer may
        /// already be past <see cref="RejoinExpiresAt"/>: <see cref="RequestRejoin"/> checks it.
        /// </summary>
        public bool HasRejoinOffer => IsCurrent && !string.IsNullOrEmpty(_rejoinCode);

        /// <summary>Join code of the session to reconnect to (null without an offer).</summary>
        public string RejoinCode => HasRejoinOffer ? _rejoinCode : null;

        /// <summary>When the offer expires, in <see cref="Time.realtimeSinceStartupAsDouble"/> seconds (0 without an offer).</summary>
        public double RejoinExpiresAt => HasRejoinOffer ? _rejoinExpiresAt : 0d;

        public string DisplayName => IsCurrent ? _displayName ?? string.Empty : string.Empty;
        public string AvatarId => IsCurrent ? _avatarId ?? string.Empty : string.Empty;

        public string RoomName => IsCurrent ? _roomName ?? string.Empty : string.Empty;
        public bool IsPublic => IsCurrent && _isPublic;
        public int MaxPlayers => IsCurrent ? _maxPlayers : 0;

        private bool IsCurrent => _generation == s_generation;

        private void OnEnable()
        {
            // Referenced from the MainMenu and the persistent root: keep the runtime state across scene loads.
            hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }

        public OnlineParticipant GetParticipant(int index)
        {
            if ((uint)index >= (uint)ParticipantCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _participants[index];
        }

        // ---- Requests (menu side) ----

        /// <summary>Asks the service to sign in. Idempotent: true when already signed in or signing in; false when no service is listening.</summary>
        public bool RequestSignIn()
        {
            if (!OnlineSessionStatusRules.CanSignIn(Status))
            {
                return true;
            }

            return Dispatch(SignInRequested);
        }

        /// <summary>Asks the service to create a session. False (with an error key) when not allowed now.</summary>
        public bool RequestCreate()
        {
            if (!CanRequestSession())
            {
                return false;
            }

            return CreateRequested != null || CreateWithOptionsRequested == null
                ? Dispatch(CreateRequested)
                : RequestCreate(OnlineRoomOptions.Default(DisplayName.Length > 0 ? DisplayName : LocalPlayerName));
        }

        public bool RequestCreate(in OnlineRoomOptions options)
        {
            if (!CanRequestSession())
            {
                return false;
            }

            Action<OnlineRoomOptions> request = CreateWithOptionsRequested;
            if (request == null)
            {
                return Reject(OnlineSessionErrorKeys.NotConfigured);
            }

            ClearError();
            request.Invoke(options);
            return true;
        }

        public bool RequestJoinById(string sessionId)
        {
            if (!CanRequestSession())
            {
                return false;
            }

            if (!IsValidSessionId(sessionId))
            {
                return Reject(OnlineSessionErrorKeys.InvalidCode);
            }

            if (WasKickedFrom(sessionId))
            {
                return Reject(OnlineSessionErrorKeys.Kicked);
            }

            Action<string> request = JoinByIdRequested;
            if (request == null)
            {
                return Reject(OnlineSessionErrorKeys.NotConfigured);
            }

            ClearError();
            request.Invoke(sessionId);
            return true;
        }

        private bool CanRequestSession()
        {
            if (OnlineSessionStatusRules.CanStartSession(Status))
            {
                return true;
            }

            return Reject(Status == OnlineSessionStatus.InSession ? OnlineSessionErrorKeys.AlreadyInSession : OnlineSessionErrorKeys.Busy);
        }

        private static bool IsValidSessionId(string sessionId)
        {
            if (string.IsNullOrEmpty(sessionId) || sessionId.Length > 64)
            {
                return false;
            }

            foreach (char character in sessionId)
            {
                if (!(character >= 'A' && character <= 'Z' || character >= 'a' && character <= 'z'
                    || character >= '0' && character <= '9' || character == '-'))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Asks the service to join by code. The code is normalized first; a malformed one is rejected here.</summary>
        public bool RequestJoin(string code)
        {
            if (!CanRequestSession())
            {
                return false;
            }

            if (!SessionCodeFormat.TryNormalize(code, out string normalized))
            {
                return Reject(OnlineSessionErrorKeys.InvalidCode);
            }

            if (JoinRequested == null)
            {
                return Reject(OnlineSessionErrorKeys.NotConfigured);
            }

            ClearError();
            JoinRequested.Invoke(normalized);
            return true;
        }

        /// <summary>Asks the service to leave the current (or starting) session. False when there is none.</summary>
        public bool RequestLeave()
        {
            if (!OnlineSessionStatusRules.CanLeave(Status))
            {
                return false;
            }

            return Dispatch(LeaveRequested);
        }

        /// <summary>
        /// Asks the service to reconnect to the session of the rejoin offer. False (with an error key) when there is no
        /// valid offer (<see cref="OnlineSessionErrorKeys.RejoinExpired"/>; an expired one is cleared), when not allowed now
        /// or when no service is listening.
        /// </summary>
        public bool RequestRejoin()
        {
            if (!HasRejoinOffer)
            {
                return Reject(OnlineSessionErrorKeys.RejoinExpired);
            }

            if (Time.realtimeSinceStartupAsDouble >= _rejoinExpiresAt)
            {
                ClearRejoinOffer();
                return Reject(OnlineSessionErrorKeys.RejoinExpired);
            }

            if (!CanRequestSession())
            {
                return false;
            }

            return Dispatch(RejoinRequested);
        }

        /// <summary>
        /// The player gives up the rejoin offer (e.g. leaves the online hub for the title), so the automatic rejoin does
        /// not bring it back to the match. Without a listening service the offer is simply dropped here. False when there
        /// was no offer.
        /// </summary>
        public bool RequestDeclineRejoin()
        {
            if (!HasRejoinOffer)
            {
                return false;
            }

            if (DeclineRejoinRequested == null)
            {
                ClearRejoinOffer();
                return true;
            }

            DeclineRejoinRequested.Invoke();
            return true;
        }

        public void SetDisplayName(string name) => SetProfileIdentity(name, AvatarId);
        public void SetAvatarId(string id) => SetProfileIdentity(DisplayName, id);

        public void SetProfileIdentity(string name, string avatarId)
        {
            EnsureCurrent();
            string cleanName = DisplayNameSanitizer.Sanitize(name);
            string cleanAvatar = AvatarIdRules.Normalize(avatarId);
            if (cleanName == DisplayName && cleanAvatar == AvatarId)
            {
                return;
            }

            _displayName = cleanName;
            _avatarId = cleanAvatar;
            Changed?.Invoke();
        }

        // ---- State (service side) ----

        /// <summary>
        /// Offers a reconnection to the session with <paramref name="code"/> until <paramref name="expiresAt"/>
        /// (<see cref="Time.realtimeSinceStartupAsDouble"/> seconds). An empty code clears the offer.
        /// </summary>
        public void SetRejoinOffer(string code, double expiresAt)
        {
            EnsureCurrent();
            if (string.IsNullOrEmpty(code))
            {
                ClearRejoinOffer();
                return;
            }

            if (string.Equals(_rejoinCode, code, StringComparison.Ordinal) && _rejoinExpiresAt == expiresAt)
            {
                return;
            }

            _rejoinCode = code;
            _rejoinExpiresAt = expiresAt;
            Changed?.Invoke();
        }

        /// <summary>Drops the rejoin offer (used, expired, or the player left on purpose).</summary>
        public void ClearRejoinOffer()
        {
            EnsureCurrent();
            if (_rejoinCode == null)
            {
                return;
            }

            _rejoinCode = null;
            _rejoinExpiresAt = 0d;
            Changed?.Invoke();
        }

        /// <summary>Moves to <paramref name="status"/> when the transition is allowed; raises <see cref="Changed"/>.</summary>
        public bool TrySetStatus(OnlineSessionStatus status) => TrySetStatus(status, isRejoining: false);

        /// <summary>Publishes the status and whether it starts a rejoin in a single notification.</summary>
        public bool TrySetStatus(OnlineSessionStatus status, bool isRejoining)
        {
            EnsureCurrent();
            if (!OnlineSessionStatusRules.CanTransition(_status, status))
            {
                return false;
            }

            _status = status;
            _isRejoining = status == OnlineSessionStatus.Joining && isRejoining;
            if (status == OnlineSessionStatus.SignedOut)
            {
                _localPlayerId = null;
                _localPlayerName = null;
                _displayName = null;
                _avatarId = null;
                _rejoinCode = null;
                _rejoinExpiresAt = 0d;
                _kickedSessions.Clear();
                ClearSessionData();
            }
            else if (status == OnlineSessionStatus.Ready)
            {
                ClearSessionData();
            }

            Changed?.Invoke();
            return true;
        }

        public void SetLocalPlayerId(string playerId)
        {
            EnsureCurrent();
            if (string.Equals(_localPlayerId, playerId, StringComparison.Ordinal))
            {
                return;
            }

            if (_localPlayerId != null)
            {
                _localPlayerName = null;
                _displayName = null;
                _avatarId = null;
                _kickedSessions.Clear();
            }

            _localPlayerId = playerId;
            Changed?.Invoke();
        }

        /// <summary>Name this machine goes by without a typed one (see <see cref="LocalPlayerName"/>).</summary>
        public void SetLocalPlayerName(string playerName)
        {
            EnsureCurrent();
            if (string.Equals(_localPlayerName, playerName, StringComparison.Ordinal))
            {
                return;
            }

            _localPlayerName = playerName;
            Changed?.Invoke();
        }

        /// <summary>Code and role of the session this machine is in.</summary>
        public void SetSession(string code, bool isHost)
        {
            EnsureCurrent();
            if (string.Equals(_code, code, StringComparison.Ordinal) && _isHost == isHost)
            {
                return;
            }

            _code = code;
            _isHost = isHost;
            Changed?.Invoke();
        }

        public void SetRoomInfo(string roomName, bool isPublic, int maxPlayers)
        {
            EnsureCurrent();
            if (_roomName == roomName && _isPublic == isPublic && _maxPlayers == maxPlayers)
            {
                return;
            }

            _roomName = roomName;
            _isPublic = isPublic;
            _maxPlayers = maxPlayers;
            Changed?.Invoke();
        }

        public void MarkKickedFrom(string sessionId)
        {
            EnsureCurrent();
            if (IsValidSessionId(sessionId) && _kickedSessions.Add(sessionId))
            {
                Changed?.Invoke();
            }
        }

        public bool WasKickedFrom(string sessionId) => IsCurrent && _kickedSessions.Contains(sessionId);

        /// <summary>Replaces the participant list with the first <paramref name="count"/> entries (at most <see cref="MaxParticipants"/>).</summary>
        public void SetParticipants(OnlineParticipant[] participants, int count)
        {
            EnsureCurrent();
            if (participants == null)
            {
                count = 0;
            }

            count = Mathf.Clamp(count, 0, Mathf.Min(MaxParticipants, participants?.Length ?? 0));
            bool changed = count != _participantCount;
            for (int i = 0; i < count; i++)
            {
                if (!changed && !_participants[i].Equals(participants[i]))
                {
                    changed = true;
                }

                _participants[i] = participants[i];
            }

            for (int i = count; i < MaxParticipants; i++)
            {
                _participants[i] = default;
            }

            _participantCount = count;
            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Records a failure as a localization key (<see cref="OnlineSessionErrorKeys"/>).</summary>
        public void SetError(string errorKey)
        {
            EnsureCurrent();
            if (string.Equals(_lastErrorKey, errorKey, StringComparison.Ordinal))
            {
                return;
            }

            _lastErrorKey = errorKey;
            Changed?.Invoke();
        }

        public void ClearError()
        {
            SetError(null);
        }

        private bool Dispatch(Action request)
        {
            if (request == null)
            {
                return Reject(OnlineSessionErrorKeys.NotConfigured);
            }

            ClearError();
            request.Invoke();
            return true;
        }

        private bool Reject(string errorKey)
        {
            SetError(errorKey);
            return false;
        }

        private void ClearSessionData()
        {
            _roomName = null;
            _isPublic = false;
            _maxPlayers = 0;
            _code = null;
            _isHost = false;
            for (int i = 0; i < MaxParticipants; i++)
            {
                _participants[i] = default;
            }

            _participantCount = 0;
        }

        private void EnsureCurrent()
        {
            if (IsCurrent)
            {
                return;
            }

            _generation = s_generation;
            _status = OnlineSessionStatus.SignedOut;
            _isRejoining = false;
            _localPlayerId = null;
            _localPlayerName = null;
            _displayName = null;
            _avatarId = null;
            _lastErrorKey = null;
            _rejoinCode = null;
            _rejoinExpiresAt = 0d;
            _kickedSessions.Clear();
            ClearSessionData();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_generation++;
        }
    }
}
