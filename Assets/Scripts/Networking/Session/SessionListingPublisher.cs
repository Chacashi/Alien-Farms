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

        private ISession _hostSession;
        private (string Map, string Mode, string State) _desired;
        private (string Map, string Mode, string State) _published;
        private double _publishAt;
        private bool _isPublishing;
        private bool _retry;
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
                _retry = false;
            }

            OnlineLobbyPhase phase = _lobby.Phase;
            if (phase == OnlineLobbyPhase.Unavailable)
            {
                return;
            }

            OnlineLobbyConfig config = _lobby.Config;
            var desired = (
                _catalog.GetMap(config.MapIndex)?.Id ?? string.Empty,
                _catalog.GetMode(config.ModeIndex)?.Id ?? string.Empty,
                phase == OnlineLobbyPhase.Starting ? SessionListingKeys.Playing : SessionListingKeys.Open);

            if (desired != _desired)
            {
                _desired = desired;
                _publishAt = Time.realtimeSinceStartupAsDouble + DebounceSeconds;
            }
        }

        private void Update()
        {
            if (_hostSession != null && !_isPublishing && (_retry || _desired != _published) &&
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
                bool saved = await _connection.TryUpdateListingAsync(listing.Map, listing.Mode, listing.State);
                if (!ReferenceEquals(_hostSession, session))
                {
                    return;
                }

                _retry = !saved;
                if (saved)
                {
                    _published = listing;
                }
                else
                {
                    _publishAt = Time.realtimeSinceStartupAsDouble + DebounceSeconds;
                }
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
