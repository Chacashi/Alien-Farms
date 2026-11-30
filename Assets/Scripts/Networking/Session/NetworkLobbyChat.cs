using System;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Networking.Data;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace AlienFarms.Networking.Session
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkLobbyState))]
    public sealed class NetworkLobbyChat : NetworkBehaviour
    {
        private const int MaxSeats = OnlineLobbyChannel.MaxSeats;
        private const double TooFastNoticeInterval = 1.0;

        [Header("Room chat")]
        [SerializeField, Tooltip("Runtime anchor shared with NetworkLobbyState.")]
        private NetworkRuntimeAnchor _anchor;

        [SerializeField, Tooltip("Online lobby channel shared with NetworkLobbyState.")]
        private OnlineLobbyChannel _lobbyChannel;

        [SerializeField, Tooltip("Chat history and requests used by the room menu.")]
        private LobbyChatChannel _chatChannel;

        [SerializeField, Tooltip("History size, rate limits and quick phrases.")]
        private ChatSettings _settings;

        [SerializeField, Tooltip("Map and mode catalog shared with NetworkLobbyState.")]
        private LobbyConfigCatalog _catalog;

        [SerializeField, Tooltip("Authoritative lobby state on this prefab.")]
        private NetworkLobbyState _lobbyState;

        [SerializeField, Tooltip("Kick handler on this prefab.")]
        private NetworkLobbyKick _kick;

        private readonly NetworkList<LobbyChatEntry> _history = new NetworkList<LobbyChatEntry>(
            readPerm: NetworkVariableReadPermission.Everyone, writePerm: NetworkVariableWritePermission.Server);
        private readonly ChatRateState[] _rate = new ChatRateState[MaxSeats];
        private readonly double[] _lastTooFast = new double[MaxSeats];
        private readonly double[] _lastReady = new double[MaxSeats];
        private readonly FixedString64Bytes[] _bucketOwners = new FixedString64Bytes[MaxSeats];
        private readonly ChatPresenceTracker _presence = new ChatPresenceTracker();
        private readonly OnlineLobbySeat[] _seats = new OnlineLobbySeat[MaxSeats];
        private readonly ChatPresenceChange[] _changes = new ChatPresenceChange[MaxSeats * 2];

        private uint _nextSequence;
        private OnlineLobbyConfig _lastConfig;
        private int _historyCapacity;
        private string _historyLocalUgsId;
        private PlayerId _historyLocalSeat;
        private bool _subscribed;
        private bool _serverSubscribed;

        private bool HasReferences => _anchor != null && _lobbyChannel != null && _chatChannel != null
            && _settings != null && _catalog != null && _lobbyState != null && _kick != null;

        private bool IsOpen => _serverSubscribed && _lobbyState.Phase == OnlineLobbyPhase.Open
            && !NetworkManager.ShutdownInProgress;

        public override void OnNetworkSpawn()
        {
            if (!HasReferences)
            {
                return;
            }

            _chatChannel.SetAvailable(false);
            _chatChannel.ClearReject();
            _historyCapacity = _settings.HistorySize;
            _chatChannel.SetCapacity(_historyCapacity);
            if (IsServer)
            {
                _history.Clear();
                _nextSequence = 0;
                for (int i = 0; i < MaxSeats; i++)
                {
                    _bucketOwners[i] = default;
                    ChatRateRules.Reset(ref _rate[i]);
                    _lastTooFast[i] = double.NegativeInfinity;
                    _lastReady[i] = double.NegativeInfinity;
                }

                _lastConfig = _lobbyChannel.Config;
                _presence.Prime(_seats, CopySeats());
                _lobbyChannel.Changed += HandleLobbyChanged;
                _kick.KickAccepted += HandleKickAccepted;
                _serverSubscribed = true;
            }

            RebuildHistory();
            _lobbyChannel.Changed += RefreshHistoryIdentity;
            _lobbyState.SessionChanged += RefreshHistoryIdentity;
            _history.OnListChanged += HandleHistoryChanged;
            _chatChannel.SendRequested += HandleSendRequested;
            _chatChannel.PhraseRequested += HandlePhraseRequested;
            _subscribed = true;
            _chatChannel.SetAvailable(true);
        }

        public override void OnNetworkDespawn() => Unsubscribe();

        public override void OnDestroy()
        {
            Unsubscribe();
            base.OnDestroy();
        }

        private void Unsubscribe()
        {
            if (_serverSubscribed)
            {
                _serverSubscribed = false;
                _lobbyChannel.Changed -= HandleLobbyChanged;
                _kick.KickAccepted -= HandleKickAccepted;
            }

            if (_subscribed)
            {
                _subscribed = false;
                _lobbyChannel.Changed -= RefreshHistoryIdentity;
                _lobbyState.SessionChanged -= RefreshHistoryIdentity;
                _history.OnListChanged -= HandleHistoryChanged;
                _chatChannel.SendRequested -= HandleSendRequested;
                _chatChannel.PhraseRequested -= HandlePhraseRequested;
                _chatChannel.SetAvailable(false);
                _chatChannel.Clear();
            }
        }

        private void HandleSendRequested(string clean)
        {
            if (IsSpawned)
            {
                SendTextRpc(new FixedString128Bytes(clean));
            }
        }

        private void HandlePhraseRequested(int id)
        {
            if (IsSpawned)
            {
                SendPhraseRpc((byte)id);
            }
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Everyone)]
        private void SendTextRpc(FixedString128Bytes text, RpcParams p = default) =>
            HandleSend(p.Receive.SenderClientId, ChatLineKind.Text, 0, text);

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Everyone)]
        private void SendPhraseRpc(byte phraseId, RpcParams p = default) =>
            HandleSend(p.Receive.SenderClientId, ChatLineKind.Phrase, phraseId, default);

        [Rpc(SendTo.SpecifiedInParams, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Server)]
        private void ChatRejectedRpc(byte reason, RpcParams p)
        {
            if (_subscribed)
            {
                _chatChannel.SetReject(ChatRejectKeys.ToKey((ChatRejectReason)reason));
            }
        }

        private void HandleSend(ulong sender, ChatLineKind kind, byte arg, in FixedString128Bytes text)
        {
            if (!_serverSubscribed || NetworkManager.ShutdownInProgress)
            {
                return;
            }

            PlayerSlot seat = FindSender(sender);
            bool seated = seat.Id != PlayerId.None;
            bool banned = seated && _anchor.Approval.IsBanned(seat.UgsPlayerId);
            ChatRejectReason reason = LobbyChatRules.Evaluate(IsOpen, seated, banned, kind, arg,
                _settings.PhraseCount, cleanEmpty: false, rateOk: true);
            if (reason != ChatRejectReason.None)
            {
                ChatRejectedRpc((byte)reason, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            string clean = kind == ChatLineKind.Text ? ChatTextRules.Clean(text.ToString()) : string.Empty;
            if (kind == ChatLineKind.Text && clean.Length == 0)
            {
                ChatRejectedRpc((byte)ChatRejectReason.Empty, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            double now = Time.realtimeSinceStartupAsDouble;
            if (!ConsumeRate(seat, now))
            {
                int index = (int)seat.Id - 1;
                if (now >= _lastTooFast[index] + TooFastNoticeInterval)
                {
                    _lastTooFast[index] = now;
                    ChatRejectedRpc((byte)ChatRejectReason.TooFast, RpcTarget.Single(sender, RpcTargetUse.Temp));
                }

                return;
            }

            AppendEntry(kind, seat.Id, arg, seat.UgsPlayerId, SanitizeName(seat.DisplayName.ToString()),
                kind == ChatLineKind.Text ? new FixedString128Bytes(clean) : default);
        }

        private PlayerSlot FindSender(ulong sender)
        {
            ServerSlotDirectory slots = _anchor.Slots;
            if (slots != null)
            {
                foreach (PlayerSlot seat in slots.Seats)
                {
                    if (seat.IsOccupied && seat.Connected && seat.ClientId == sender)
                    {
                        return seat;
                    }
                }
            }

            return default;
        }

        private bool ConsumeRate(in PlayerSlot seat, double now)
        {
            int index = (int)seat.Id - 1;
            if (!_bucketOwners[index].Equals(seat.UgsPlayerId))
            {
                _bucketOwners[index] = seat.UgsPlayerId;
                ChatRateRules.Reset(ref _rate[index]);
            }

            return ChatRateRules.TryConsume(ref _rate[index], now, _settings.Limits);
        }

        private int CopySeats()
        {
            int count = _lobbyChannel.SeatCount;
            for (int i = 0; i < count; i++)
            {
                _seats[i] = _lobbyChannel.GetSeat(i);
            }

            return count;
        }

        private void HandleLobbyChanged()
        {
            OnlineLobbyConfig config = _lobbyChannel.Config;
            int count = CopySeats();
            if (!IsOpen)
            {
                _presence.Prime(_seats, count);
                _lastConfig = config;
                return;
            }

            OnlineLobbyConfig previous = _lastConfig;
            _lastConfig = config;
            bool configChanged = config.Revision != previous.Revision;
            int changeCount = _presence.Update(_seats, count, _changes, readyReset: configChanged);
            for (int i = 0; i < changeCount; i++)
            {
                ChatPresenceChange change = _changes[i];
                int index = (int)change.Seat.Id - 1;
                if (change.Kind == ChatLineKind.Joined)
                {
                    _lastReady[index] = double.NegativeInfinity;
                }

                if (change.Kind == ChatLineKind.Ready)
                {
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (now < _lastReady[index] + _settings.ReadyLineCooldown)
                    {
                        continue;
                    }

                    _lastReady[index] = now;
                }

                AppendEntry(change.Kind, change.Seat.Id, 0, default, SanitizeName(change.Seat.DisplayName), default);
            }

            if (!configChanged || previous.Revision == 0 || config.Revision == 0)
            {
                return;
            }

            if (config.MapIndex != previous.MapIndex && (uint)config.MapIndex <= byte.MaxValue
                && _catalog.GetMap(config.MapIndex) != null)
            {
                AppendEntry(ChatLineKind.MapChanged, PlayerId.None, (byte)config.MapIndex, default, default, default);
            }

            if (config.ModeIndex != previous.ModeIndex && (uint)config.ModeIndex <= byte.MaxValue
                && _catalog.GetMode(config.ModeIndex) != null)
            {
                AppendEntry(ChatLineKind.ModeChanged, PlayerId.None, (byte)config.ModeIndex, default, default, default);
            }
        }

        private void HandleKickAccepted(PlayerId seat, FixedString32Bytes name)
        {
            if (IsOpen)
            {
                _presence.MarkKicked(seat);
                AppendEntry(ChatLineKind.Kicked, seat, 0, default, SanitizeName(name.ToString()), default);
            }
        }

        private void AppendEntry(ChatLineKind kind, PlayerId seat, byte arg, in FixedString64Bytes ugsId,
            in FixedString32Bytes name, in FixedString128Bytes text)
        {
            while (_history.Count >= _historyCapacity)
            {
                _history.RemoveAt(0);
            }

            _history.Add(new LobbyChatEntry(++_nextSequence, kind, seat, arg,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ugsId, name, text));
        }

        private void HandleHistoryChanged(NetworkListEvent<LobbyChatEntry> change)
        {
            switch (change.Type)
            {
                case NetworkListEvent<LobbyChatEntry>.EventType.Add:
                    // At capacity the channel ring also evicts its oldest entry.
                    if (_chatChannel.Count == _history.Count - 1
                        || _chatChannel.Count == _historyCapacity && _history.Count == _historyCapacity)
                    {
                        PublishEntry(change.Value);
                    }
                    else
                    {
                        RebuildHistory();
                    }

                    break;
                case NetworkListEvent<LobbyChatEntry>.EventType.RemoveAt:
                    // An eviction is followed by an Add. Publish both changes together.
                    break;
                default:
                    RebuildHistory();
                    break;
            }
        }

        private void RefreshHistoryIdentity()
        {
            if (_historyLocalSeat != _lobbyChannel.LocalPlayerId
                || !string.Equals(_historyLocalUgsId, _lobbyState.LocalUgsId, StringComparison.Ordinal))
            {
                RebuildHistory();
            }
        }

        private void RebuildHistory()
        {
            _historyLocalUgsId = _lobbyState.LocalUgsId;
            _historyLocalSeat = _lobbyChannel.LocalPlayerId;
            string reject = _chatChannel.LastRejectKey;
            _chatChannel.Clear();
            for (int i = 0; i < _history.Count; i++)
            {
                PublishEntry(_history[i]);
            }

            _chatChannel.SetReject(reject);
        }

        private void PublishEntry(in LobbyChatEntry entry) =>
            _chatChannel.Append(entry.ToChatLine(_historyLocalUgsId, _historyLocalSeat));

        private static FixedString32Bytes SanitizeName(string name) =>
            new FixedString32Bytes(DisplayNameSanitizer.FitToPayload(DisplayNameSanitizer.Sanitize(name)));

        private void OnValidate()
        {
            if (_lobbyState == null)
            {
                TryGetComponent(out _lobbyState);
            }

            if (_kick == null)
            {
                TryGetComponent(out _kick);
            }

            if (!HasReferences)
            {
                Debug.LogWarning($"[{nameof(NetworkLobbyChat)}] Assign all room chat references on '{name}'.", this);
            }
        }
    }
}
