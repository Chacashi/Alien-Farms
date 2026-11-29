using System;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Data;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace AlienFarms.Networking.Session
{
    [DisallowMultipleComponent]
    public sealed class SessionListingPublisher : MonoBehaviour
    {
        private const double DebounceSeconds = 1d;

        [SerializeField] private OnlineSessionChannel _session;
        [SerializeField] private OnlineLobbyChannel _lobby;
        [SerializeField] private RelaySessionConnection _connection;
        [SerializeField] private LobbyConfigCatalog _catalog;

        private readonly SessionListingBackoff _backoff = new SessionListingBackoff();
        private ISession _hostSession;
        private (string Map, string Mode, string State) _desired;
        private (string Map, string Mode, string State) _published;
        private double _publishAt;
        private bool _isPublishing;
        private bool _sessionMissing;
        private bool _configured;

        private void OnEnable()
        {
            _configured = _session != null && _lobby != null && _connection != null && _catalog != null;
            if (!_configured)
            {
                return;
            }

            _session.Changed += HandleChanged;
            _lobby.Changed += HandleChanged;
            HandleChanged();
        }

        private void OnDisable()
        {
            if (_configured)
            {
                _session.Changed -= HandleChanged;
                _lobby.Changed -= HandleChanged;
            }

            _configured = false;
        }

        private void HandleChanged()
        {
            ISession session = _session.Status == OnlineSessionStatus.InSession ? _connection.Session : null;
            if (session == null || !session.IsHost)
            {
                _hostSession = null;
                return;
            }

            if (!ReferenceEquals(_hostSession, session))
            {
                _hostSession = session;
                _published = (
                    LobbyListingRules.ReadProperty(session.Properties, SessionListingKeys.Map),
                    LobbyListingRules.ReadProperty(session.Properties, SessionListingKeys.Mode),
                    LobbyListingRules.ReadProperty(session.Properties, SessionListingKeys.State));
                _desired = _published;
                _backoff.Reset();
                _sessionMissing = false;
                _publishAt = 0d;
            }

            OnlineLobbyPhase phase = _lobby.Phase;
            if (phase == OnlineLobbyPhase.Unavailable)
            {
                return;
            }

            OnlineLobbyConfig config = _lobby.Config;
            MatchMapDefinition map = _catalog.GetMap(config.MapIndex);
            MatchModeDefinition mode = _catalog.GetMode(config.ModeIndex);
            var desired = (
                map != null ? map.Id : string.Empty,
                mode != null ? mode.Id : string.Empty,
                phase == OnlineLobbyPhase.Starting ? SessionListingKeys.Playing : SessionListingKeys.Open);

            if (desired != _desired)
            {
                _desired = desired;
                _publishAt = Math.Max(_publishAt, Time.realtimeSinceStartupAsDouble + DebounceSeconds);
            }
        }

        private void Update()
        {
            if (_hostSession != null && !_sessionMissing && !_isPublishing &&
                _connection != null && ReferenceEquals(_connection.Session, _hostSession) && _hostSession.IsHost &&
                (_backoff.HasFailed || _desired != _published) &&
                Time.realtimeSinceStartupAsDouble >= _publishAt)
            {
                _ = PublishAsync(_hostSession, _desired);
            }
        }

        private async Task PublishAsync(ISession session, (string Map, string Mode, string State) listing)
        {
            _isPublishing = true;
            try
            {
                await RelaySessionConnection.UpdateListingAsync(session, listing.Map, listing.Mode, listing.State);
                if (ReferenceEquals(_hostSession, session))
                {
                    _backoff.Reset();
                    _published = listing;
                }
            }
            catch (Exception exception)
            {
                if (!ReferenceEquals(_hostSession, session))
                {
                    return;
                }

                if (!_backoff.HasFailed)
                {
                    Debug.LogWarning($"[{nameof(SessionListingPublisher)}] Could not publish the lobby listing: {exception.Message}", this);
                }

                string error = OnlineSessionErrorMapper.FromException(exception);
                _sessionMissing = error == OnlineSessionErrorKeys.SessionNotFound || error == OnlineSessionErrorKeys.HostLeft;
                _publishAt = Time.realtimeSinceStartupAsDouble + _backoff.RecordFailure();
            }
            finally
            {
                _isPublishing = false;
            }
        }

        private void OnValidate()
        {
            if (_session == null || _lobby == null || _connection == null || _catalog == null)
            {
                Debug.LogWarning($"[{nameof(SessionListingPublisher)}] Assign the session and lobby channels, Relay connection and catalog on '{name}'.", this);
            }
        }
    }
}
