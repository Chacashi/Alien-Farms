using System;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Utilities;
using UnityEngine;

namespace AlienFarms.Audio
{
    [DisallowMultipleComponent]
    public sealed class OnlineSessionSfxPlayer : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField, Tooltip("Sound cues for the online session and room.")]
        private UiSfxLibrary _library;

        [SerializeField, Tooltip("Runtime channel that publishes the online session status.")]
        private OnlineSessionChannel _session;

        [SerializeField, Tooltip("Runtime channel that publishes the online room seats.")]
        private OnlineLobbyChannel _lobby;

        [SerializeField, Tooltip("Optional runtime channel for room browser sounds.")]
        private LobbyBrowserChannel _browser;

        [SerializeField, Tooltip("Optional runtime channel for lobby chat sounds.")]
        private LobbyChatChannel _chat;

        [SerializeField, Tooltip("Play character pick sounds for remote seats as well as the local seat.")]
        private bool _playRemotePicks = true;

        [Header("Voices")]
        [SerializeField, Tooltip("Pooled AudioSources routed to AlienFarmsMixer > SFX.")]
        private AudioSource[] _voices;

        private readonly UiSfxCue[] _buffer = new UiSfxCue[5];
        private SfxVoicePool _pool;
        private IRandomSource _rng;
        private OnlineSessionStatus _lastStatus;
        private OnlineLobbySnapshot _lastLobby;
        private LobbyBrowserStatus _lastBrowserStatus;
        private bool _chatWasAvailable;
        private uint _chatSequence;
        private float _chatArmTime;
        private float _lastRoomCueTime;
        private string _lastChatRejectKey;
        private bool _joiningIsRejoin;
        private bool _roomWasOpen;
        private UiSfxCue _pendingCue;
        private float _pendingCueTime;

        private void Awake()
        {
            _pool = new SfxVoicePool(_voices);
            _rng = new SystemRandomSource(Environment.TickCount);
        }

        private void OnEnable()
        {
            _lastRoomCueTime = float.NegativeInfinity;

            if (_session != null)
            {
                _lastStatus = _session.Status;
                _joiningIsRejoin = _session.IsRejoining;
                _session.Changed += HandleSessionChanged;
            }

            if (_lobby != null)
            {
                _lastLobby = OnlineLobbySnapshot.Capture(_lobby);
                _roomWasOpen = _lastLobby.Phase == OnlineLobbyPhase.Open;
                _lobby.Changed += HandleLobbyChanged;
            }

            if (_browser != null)
            {
                _lastBrowserStatus = _browser.Status;
                _browser.Changed += HandleBrowserChanged;
            }

            if (_chat != null)
            {
                _chatWasAvailable = false;
                _chatSequence = 0;
                _lastChatRejectKey = _chat.LastRejectKey;
                if (_chat.IsAvailable)
                {
                    ArmChat();
                    ConsumeChatLines(armed: false);
                }

                _chat.Changed += HandleChatChanged;
            }
        }

        private void Start()
        {
            if (_session != null && _library != null
                && OnlineSessionCueRules.IsArrivalNotice(_session.Status, _session.LastErrorKey))
            {
                _pendingCue = UiSfxCue.ConnectionLost;
                _pendingCueTime = Time.unscaledTime + _library.ArrivalCueDelay;
            }
        }

        private void Update()
        {
            if (_pendingCue == UiSfxCue.None || Time.unscaledTime < _pendingCueTime)
            {
                return;
            }

            UiSfxCue cue = _pendingCue;
            _pendingCue = UiSfxCue.None;
            Play(cue);
        }

        private void OnDisable()
        {
            _pendingCue = UiSfxCue.None;

            if (_session != null)
            {
                _session.Changed -= HandleSessionChanged;
            }

            if (_lobby != null)
            {
                _lobby.Changed -= HandleLobbyChanged;
            }

            if (_browser != null)
            {
                _browser.Changed -= HandleBrowserChanged;
            }

            if (_chat != null)
            {
                _chat.Changed -= HandleChatChanged;
            }
        }

        private void HandleSessionChanged()
        {
            OnlineSessionStatus status = _session.Status;
            if (status == _lastStatus)
            {
                return;
            }

            if (status == OnlineSessionStatus.Joining)
            {
                _joiningIsRejoin = _session.IsRejoining;
            }

            string errorKey = _session.LastErrorKey;
            UiSfxCue cue = OnlineSessionCueRules.OnStatusChanged(_lastStatus, status,
                hasError: !string.IsNullOrEmpty(errorKey), _joiningIsRejoin, _roomWasOpen,
                wasKicked: errorKey == OnlineSessionErrorKeys.Kicked,
                fromBrowser: _browser != null && _browser.IsBrowsing);
            if (status == OnlineSessionStatus.InSession)
            {
                _roomWasOpen = false;
            }

            _lastStatus = status;
            if (cue is UiSfxCue.Kicked or UiSfxCue.JoinRoom or UiSfxCue.BrowserJoin
                or UiSfxCue.ConnectionSucceeded or UiSfxCue.PlayerReconnected)
            {
                PlayRoomCue(cue);
            }
            else
            {
                Play(cue);
            }
        }

        private void HandleLobbyChanged()
        {
            OnlineLobbySnapshot current = OnlineLobbySnapshot.Capture(_lobby);
            if (current.Phase == OnlineLobbyPhase.Open)
            {
                _roomWasOpen = true;
            }
            else if (current.Phase == OnlineLobbyPhase.Starting)
            {
                _roomWasOpen = false;
            }

            int count = OnlineLobbyCueRules.Diff(_lastLobby, current, _playRemotePicks, _buffer);
            _lastLobby = current;
            for (int i = 0; i < count; i++)
            {
                PlayRoomCue(_buffer[i]);
            }
        }

        private void HandleBrowserChanged()
        {
            LobbyBrowserStatus previous = _lastBrowserStatus;
            _lastBrowserStatus = _browser.Status;
            if (previous == LobbyBrowserStatus.Loading && _lastBrowserStatus == LobbyBrowserStatus.Loaded
                && _browser.IsBrowsing)
            {
                Play(UiSfxCue.BrowserRefresh);
            }
        }

        private void HandleChatChanged()
        {
            string rejectKey = _chat.LastRejectKey;
            bool rejected = rejectKey != null && rejectKey != _lastChatRejectKey;
            _lastChatRejectKey = rejectKey;

            UiSfxCue cue = UiSfxCue.None;
            if (!_chat.IsAvailable)
            {
                _chatWasAvailable = false;
                _chatSequence = 0;
            }
            else
            {
                if (!_chatWasAvailable)
                {
                    ArmChat();
                }

                cue = ConsumeChatLines(Time.unscaledTime >= _chatArmTime);
            }

            if (rejected)
            {
                cue = UiSfxCue.ChatError;
            }

            if (cue == UiSfxCue.ChatNotice && _library != null
                && Time.unscaledTime - _lastRoomCueTime < _library.ChatNoticeSuppressWindow)
            {
                return;
            }

            Play(cue);
        }

        private void ArmChat()
        {
            _chatWasAvailable = true;
            _chatArmTime = Time.unscaledTime + (_library != null ? _library.ChatArmDelay : 0f);
        }

        private UiSfxCue ConsumeChatLines(bool armed)
        {
            uint previousSequence = _chatSequence;
            UiSfxCue selected = UiSfxCue.None;
            for (int i = 0; i < _chat.Count; i++)
            {
                ChatLine line = _chat.GetLine(i);
                if (line.Sequence <= previousSequence)
                {
                    continue;
                }

                // Keep the high-water mark even while silent or when older history is replayed.
                _chatSequence = Math.Max(_chatSequence, line.Sequence);
                if (armed)
                {
                    UiSfxCue cue = LobbyChatCueRules.ForLine(line);
                    if (selected == UiSfxCue.None || cue == UiSfxCue.ChatMessage
                        || (cue == UiSfxCue.ChatSent && selected == UiSfxCue.ChatNotice))
                    {
                        selected = cue;
                    }
                }
            }

            return selected;
        }

        private void PlayRoomCue(UiSfxCue cue)
        {
            if (Play(cue))
            {
                _lastRoomCueTime = Time.unscaledTime;
            }
        }

        private bool Play(UiSfxCue cue)
        {
            return _library != null && cue != UiSfxCue.None && _pool.Play(_library.Get(cue), _rng);
        }

        private void OnValidate()
        {
            if (_library == null || _session == null || _lobby == null)
            {
                Debug.LogWarning($"[{nameof(OnlineSessionSfxPlayer)}] Assign the library, session channel and lobby channel on '{name}'.", this);
            }

            SfxVoicePool.ValidateVoices(this, _voices);
        }
    }
}
