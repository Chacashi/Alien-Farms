using System;
using System.Collections;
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
    public sealed class NetworkLobbyKick : NetworkBehaviour
    {
        private const float NoticeSeconds = 0.5f;

        [SerializeField, Tooltip("Runtime anchor shared with NetworkLobbyState.")]
        private NetworkRuntimeAnchor _anchor;

        [SerializeField, Tooltip("Online lobby channel shared with NetworkLobbyState.")]
        private OnlineLobbyChannel _lobbyChannel;

        [SerializeField, Tooltip("Authoritative lobby state on this prefab.")]
        private NetworkLobbyState _lobbyState;

        private NetworkManager _manager;
        private Coroutine _disconnectDelay;
        // A 1v1 lobby has only one remote seat to kick.
        private ulong _pendingClientId;
        private string _pendingUgsId;

        internal event Action<PlayerId, FixedString32Bytes> KickAccepted;

        public override void OnNetworkSpawn()
        {
            if (!IsHost || _anchor == null || _lobbyChannel == null || _lobbyState == null)
            {
                return;
            }

            _manager = NetworkManager;
            _manager.OnClientDisconnectCallback += HandleDisconnect;
            _lobbyChannel.KickRequested += HandleKickRequested;
        }

        public override void OnNetworkDespawn()
        {
            Unsubscribe();
        }

        public override void OnDestroy()
        {
            Unsubscribe();
            base.OnDestroy();
        }

        private void Unsubscribe()
        {
            if (_manager != null)
            {
                _manager.OnClientDisconnectCallback -= HandleDisconnect;
                _lobbyChannel.KickRequested -= HandleKickRequested;
                _manager = null;
            }

            ClearPendingKick();
        }

        private void HandleKickRequested(PlayerId id)
        {
            NetworkRootLifetime root = _anchor.Root;
            ConnectionApprovalHandler approval = root != null ? root.Approval : null;
            if (_pendingUgsId != null || approval == null || approval.IsServerStopping || root.LeaveNotice == null
                || root.SessionService == null || root.SessionService.CurrentSession?.IsHost != true
                || !approval.Slots.TryGet(id, out PlayerSlot target)
                || !KickRules.Evaluate(IsHost, _lobbyState.Phase, _manager.LocalClientId, target)
                || !_manager.ConnectedClients.ContainsKey(target.ClientId)
                || !approval.BanForSession(target.UgsPlayerId))
            {
                return;
            }

            _pendingClientId = target.ClientId;
            _pendingUgsId = target.UgsPlayerId.ToString();
            KickAccepted?.Invoke(target.Id, target.DisplayName);
            approval.NotifyLeaving(target.ClientId);
            root.LeaveNotice.SendKickNotice(target.ClientId);
            _disconnectDelay = StartCoroutine(DisconnectAfterNotice(target.ClientId));
        }

        private IEnumerator DisconnectAfterNotice(ulong clientId)
        {
            yield return new WaitForSecondsRealtime(NoticeSeconds);
            _disconnectDelay = null;
            if (IsSpawned && IsHost && !_manager.ShutdownInProgress && _manager.ConnectedClients.ContainsKey(clientId))
            {
                _manager.DisconnectClient(clientId, DisconnectReasons.Kicked);
            }
        }

        private void HandleDisconnect(ulong clientId)
        {
            if (_pendingUgsId == null || clientId != _pendingClientId)
            {
                return;
            }

            string ugsId = _pendingUgsId;
            ClearPendingKick();
            OnlineSessionService service = _anchor.Root?.SessionService;
            if (service != null)
            {
                _ = service.TryRemovePlayerAsync(ugsId);
            }
        }

        private void ClearPendingKick()
        {
            _pendingUgsId = null;
            if (_disconnectDelay != null)
            {
                StopCoroutine(_disconnectDelay);
                _disconnectDelay = null;
            }
        }

        private void OnValidate()
        {
            if (_lobbyState == null)
            {
                TryGetComponent(out _lobbyState);
            }

            if (_anchor == null || _lobbyChannel == null || _lobbyState == null)
            {
                Debug.LogWarning($"[{nameof(NetworkLobbyKick)}] Assign the runtime anchor, lobby channel and lobby state on '{name}'.", this);
            }
        }
    }
}
