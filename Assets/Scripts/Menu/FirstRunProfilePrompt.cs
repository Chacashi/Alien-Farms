using AlienFarms.Data;
using UnityEngine;

namespace AlienFarms.Menu
{
    [DisallowMultipleComponent]
    public sealed class FirstRunProfilePrompt : MonoBehaviour
    {
        [SerializeField] private PlayerProfileChannel _profile;
        [SerializeField] private MenuFlowController _flow;

        private bool _pending;

        private void OnEnable()
        {
            _profile.Changed += CheckProfile;
            CheckProfile();
        }

        private void OnDisable() => _profile.Changed -= CheckProfile;

        private void Update()
        {
            if (_pending && _flow.CanOpenFromTitle)
            {
                _flow.OpenOnlineProfile();
            }
        }

        private void CheckProfile() => _pending = _profile.NeedsFirstRun;

        private void OnValidate()
        {
            if (_profile == null || _flow == null)
            {
                Debug.LogWarning($"[{nameof(FirstRunProfilePrompt)}] Missing profile channel or menu flow.", this);
            }
        }
    }
}
