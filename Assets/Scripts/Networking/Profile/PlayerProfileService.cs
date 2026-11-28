using AlienFarms.Data;
using AlienFarms.Networking.Session;
using UnityEngine;

namespace AlienFarms.Networking.Profile
{
    [DisallowMultipleComponent]
    public sealed class PlayerProfileService : MonoBehaviour
    {
        [SerializeField] private PlayerProfileSettings _settings;
        [SerializeField] private AvatarCatalog _avatars;
        [SerializeField] private PlayerProfileChannel _profile;
        [SerializeField] private OnlineSessionChannel _session;
        [SerializeField] private OnlineSessionService _sessionService;

        private PlayerProfileSync _sync;

        private void OnEnable()
        {
            if (!ValidateReferences())
            {
                return;
            }

            var store = new SimulatedFailureProfileStore(
                new CloudSavePlayerProfileStore(_settings.Limits, _avatars), () => _settings.SimulateProfileFailure);
            var names = new UgsPlayerNameGateway(_sessionService.Bootstrapper);
            _sync = new PlayerProfileSync(store, names, new PlayerPrefsLegacyNameSource(),
                _session, _profile, _settings, _avatars.Contains, _avatars.DefaultId, _sessionService.RepublishLocalPlayerName);
            _sync.Start();
        }

        private void OnDisable()
        {
            _sync?.Dispose();
            _sync = null;
        }

        private void OnValidate() => ValidateReferences();

        private bool ValidateReferences()
        {
            if (_settings != null && _avatars != null && _profile != null && _session != null && _sessionService != null)
            {
                return true;
            }

            Debug.LogWarning($"[{nameof(PlayerProfileService)}] Assign the profile settings, catalog, channels and session service.", this);
            return false;
        }
    }
}
