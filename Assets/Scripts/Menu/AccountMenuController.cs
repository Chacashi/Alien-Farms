using AlienFarms.Data;
using AlienFarms.UI;
using UnityEngine;

namespace AlienFarms.Menu
{
    [DisallowMultipleComponent]
    public sealed class AccountMenuController : MonoBehaviour
    {
        [SerializeField] private OnlineAccountChannel _account;
        [SerializeField] private OnlineSessionChannel _session;
        [SerializeField] private AccountPanelView _view;

        private bool HasReferences => _account != null && _session != null && _view != null;

        private void OnValidate()
        {
            if (!HasReferences)
            {
                Debug.LogWarning($"[{nameof(AccountMenuController)}] Missing account panel references.", this);
            }
        }

        private void OnEnable()
        {
            if (!HasReferences)
            {
                return;
            }

            _account.Changed += Refresh;
            _session.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_account != null)
            {
                _account.Changed -= Refresh;
            }

            if (_session != null)
            {
                _session.Changed -= Refresh;
            }
        }

        public void OnAccountButton()
        {
            if (!isActiveAndEnabled || !HasReferences)
            {
                return;
            }

            var (mode, interactable) = Resolve();
            if (!interactable)
            {
                return;
            }

            switch (mode)
            {
                case AccountButtonMode.SignInGoogle:
                    _account.RequestGoogleSignIn();
                    break;
                case AccountButtonMode.Cancel:
                    _account.RequestCancel();
                    break;
                case AccountButtonMode.SignOut:
                    _account.RequestSignOut();
                    break;
            }
        }

        private (AccountButtonMode Mode, bool Interactable) Resolve() =>
            AccountMenuRules.Resolve(_session.Status, _account.Status, _account.Provider, _account.IsAvailable);

        private void Refresh()
        {
            var (mode, interactable) = Resolve();
            _view.SetMode(mode, interactable);
            _view.SetProvider(_account.Provider);
            string error = _account.LastErrorKey;
            _view.SetMessage(error ?? _account.LastInfoKey, error != null);
        }
    }
}
