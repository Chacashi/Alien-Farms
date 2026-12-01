using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "UiSfxLibrary", menuName = "Alien Farms/Audio/UI Sfx Library")]
    public sealed class UiSfxLibrary : ScriptableObject
    {
        [Header("Create Room")]
        [SerializeField, Tooltip("Plays when an online room creation begins.")]
        private SoundCue _createRoom = new SoundCue();

        [Header("Join Room")]
        [SerializeField, Tooltip("Plays when an online room join begins.")]
        private SoundCue _joinRoom = new SoundCue();

        [Header("Character Confirm")]
        [SerializeField, Tooltip("Plays when a player locks a character pick.")]
        private SoundCue _characterConfirm = new SoundCue();

        [Header("Character Release")]
        [SerializeField, Tooltip("Plays when a player releases a character pick.")]
        private SoundCue _characterRelease = new SoundCue();

        [Header("Player Joined")]
        [SerializeField, Tooltip("Plays when another player joins.")]
        private SoundCue _playerJoined = new SoundCue();

        [Header("Connection Succeeded")]
        [SerializeField, Tooltip("Plays when an online session connects.")]
        private SoundCue _connectionSucceeded = new SoundCue();

        [Header("Connection Lost")]
        [SerializeField, Tooltip("Plays when a connection is lost.")]
        private SoundCue _connectionLost = new SoundCue();

        [Header("Match Suspended")]
        [SerializeField, Tooltip("Plays when a match is suspended.")]
        private SoundCue _matchSuspended = new SoundCue();

        [Header("Player Reconnected")]
        [SerializeField, Tooltip("Plays when a player reconnects.")]
        private SoundCue _playerReconnected = new SoundCue();

        [Header("Match Resumed")]
        [SerializeField, Tooltip("Plays when a match resumes.")]
        private SoundCue _matchResumed = new SoundCue();

        [Header("Match Paused")]
        [SerializeField, Tooltip("Plays when a match is paused.")]
        private SoundCue _matchPaused = new SoundCue();

        [Header("Ready On")]
        [SerializeField, Tooltip("Plays when a player becomes ready.")]
        private SoundCue _readyOn = new SoundCue();

        [Header("Ready Off")]
        [SerializeField, Tooltip("Plays when a player becomes unready.")]
        private SoundCue _readyOff = new SoundCue();

        [Header("Kicked")]
        [SerializeField, Tooltip("Plays when the local player is removed from the room.")]
        private SoundCue _kicked = new SoundCue();

        [Header("Room Config Changed")]
        [SerializeField, Tooltip("Plays when the room map or mode changes.")]
        private SoundCue _roomConfigChanged = new SoundCue();

        [Header("Match Starting")]
        [SerializeField, Tooltip("Plays when the room starts the match.")]
        private SoundCue _matchStarting = new SoundCue();

        [Header("Browser Refresh")]
        [SerializeField, Tooltip("Plays when the room browser finishes loading results.")]
        private SoundCue _browserRefresh = new SoundCue();

        [Header("Browser Join")]
        [SerializeField, Tooltip("Plays when a join begins from the room browser.")]
        private SoundCue _browserJoin = new SoundCue();

        [Header("Chat Message")]
        [SerializeField, Tooltip("Plays when a remote chat message or phrase arrives.")]
        private SoundCue _chatMessage = new SoundCue();

        [Header("Chat Notice")]
        [SerializeField, Tooltip("Plays for a system notice in the lobby chat.")]
        private SoundCue _chatNotice = new SoundCue();

        [Header("Chat Error")]
        [SerializeField, Tooltip("Plays when a chat request is rejected.")]
        private SoundCue _chatError = new SoundCue();

        [Header("Chat Sent")]
        [SerializeField, Tooltip("Plays when a local chat message or phrase is published.")]
        private SoundCue _chatSent = new SoundCue();

        [Header("Timing")]
        [SerializeField, Min(0f), Tooltip("Seconds between 'reconnected' and 'match resumed'.")]
        private float _resumeAfterReconnectDelay = 0.6f;

        [SerializeField, Min(0f), Tooltip("Delay of the arrival notice when MainMenu loads after losing the connection.")]
        private float _arrivalCueDelay = 0.3f;

        [SerializeField, Min(0f), Tooltip("Seconds after a room cue during which a chat system notice stays silent, so the room sound is not doubled")]
        private float _chatNoticeSuppressWindow = 0.5f;

        [SerializeField, Min(0f), Tooltip("Seconds after the chat opens during which history lines (late join, rebuild) play no sound")]
        private float _chatArmDelay = 1f;

        public float ResumeAfterReconnectDelay => _resumeAfterReconnectDelay;
        public float ArrivalCueDelay => _arrivalCueDelay;
        public float ChatNoticeSuppressWindow => _chatNoticeSuppressWindow;
        public float ChatArmDelay => _chatArmDelay;

        public SoundCue Get(UiSfxCue cue) => cue switch
        {
            UiSfxCue.CreateRoom => _createRoom,
            UiSfxCue.JoinRoom => _joinRoom,
            UiSfxCue.CharacterConfirm => _characterConfirm,
            UiSfxCue.CharacterRelease => _characterRelease,
            UiSfxCue.PlayerJoined => _playerJoined,
            UiSfxCue.ConnectionSucceeded => _connectionSucceeded,
            UiSfxCue.ConnectionLost => _connectionLost,
            UiSfxCue.MatchSuspended => _matchSuspended,
            UiSfxCue.PlayerReconnected => _playerReconnected,
            UiSfxCue.MatchResumed => _matchResumed,
            UiSfxCue.MatchPaused => _matchPaused,
            UiSfxCue.ReadyOn => _readyOn,
            UiSfxCue.ReadyOff => _readyOff,
            UiSfxCue.Kicked => _kicked,
            UiSfxCue.RoomConfigChanged => _roomConfigChanged,
            UiSfxCue.MatchStarting => _matchStarting,
            UiSfxCue.BrowserRefresh => _browserRefresh,
            UiSfxCue.BrowserJoin => _browserJoin,
            UiSfxCue.ChatMessage => _chatMessage,
            UiSfxCue.ChatNotice => _chatNotice,
            UiSfxCue.ChatError => _chatError,
            UiSfxCue.ChatSent => _chatSent,
            _ => null
        };

        private void OnValidate()
        {
            ValidateCue(_createRoom, "Create Room");
            ValidateCue(_joinRoom, "Join Room");
            ValidateCue(_characterConfirm, "Character Confirm");
            ValidateCue(_characterRelease, "Character Release");
            ValidateCue(_playerJoined, "Player Joined");
            ValidateCue(_connectionSucceeded, "Connection Succeeded");
            ValidateCue(_connectionLost, "Connection Lost");
            ValidateCue(_matchSuspended, "Match Suspended");
            ValidateCue(_playerReconnected, "Player Reconnected");
            ValidateCue(_matchResumed, "Match Resumed");
            ValidateCue(_matchPaused, "Match Paused");
            ValidateCue(_readyOn, "Ready On");
            ValidateCue(_readyOff, "Ready Off");
            ValidateCue(_kicked, "Kicked");
            ValidateCue(_roomConfigChanged, "Room Config Changed");
            ValidateCue(_matchStarting, "Match Starting");
            ValidateCue(_browserRefresh, "Browser Refresh");
            ValidateCue(_browserJoin, "Browser Join");
            ValidateCue(_chatMessage, "Chat Message");
            ValidateCue(_chatNotice, "Chat Notice");
            ValidateCue(_chatError, "Chat Error");
            ValidateCue(_chatSent, "Chat Sent");
            _resumeAfterReconnectDelay = Mathf.Max(0f, _resumeAfterReconnectDelay);
            _arrivalCueDelay = Mathf.Max(0f, _arrivalCueDelay);
            _chatNoticeSuppressWindow = Mathf.Max(0f, _chatNoticeSuppressWindow);
            _chatArmDelay = Mathf.Max(0f, _chatArmDelay);
        }

        private void ValidateCue(SoundCue cue, string label)
        {
            cue?.Sanitize();
            WarnIfSilent(cue, label);
        }

        private void WarnIfSilent(SoundCue cue, string label)
        {
            if (cue == null || !cue.HasClips)
            {
                Debug.LogWarning($"[{nameof(UiSfxLibrary)}] '{name}' has no clips for {label}; the cue will be silent.", this);
            }
        }
    }
}
