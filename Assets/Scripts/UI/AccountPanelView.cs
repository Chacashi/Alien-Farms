using AlienFarms.Core;
using AlienFarms.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class AccountPanelView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _buttonLabel;
        [SerializeField, Tooltip("Optional icon visible only in Google sign-in mode.")] private GameObject _googleIcon;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Selectable _below;
        [SerializeField] private Color _errorColor = new Color(1f, 0.45f, 0.45f);

        private readonly LocalizedString _statusEntry = new(LocalizationKeys.UiTable, LocalizationKeys.AccountStatusGuest);
        private readonly LocalizedString _labelEntry = new(LocalizationKeys.UiTable, LocalizationKeys.AccountLabelSignInGoogle);
        private readonly LocalizedString _messageEntry = new(LocalizationKeys.UiTable, LocalizationKeys.AccountInfoLinked);
        private LocalizedStringBinding _statusBinding;
        private LocalizedStringBinding _labelBinding;
        private LocalizedStringBinding _messageBinding;
        private AccountButtonMode _mode;
        private AccountProvider _provider;
        private string _messageKey;
        private bool _isError;
        private Color _infoColor;

        private void OnValidate()
        {
            if (_status == null || _button == null || _buttonLabel == null || _message == null || _below == null)
            {
                Debug.LogWarning($"[{nameof(AccountPanelView)}] Missing account row references.", this);
            }
        }

        private void Awake()
        {
            _infoColor = _message != null ? _message.color : Color.white;
            RefreshGoogleIcon();
            _statusBinding = new LocalizedStringBinding(_statusEntry, RefreshStatus);
            _labelBinding = new LocalizedStringBinding(_labelEntry, RefreshLabel);
            _messageBinding = new LocalizedStringBinding(_messageEntry, () => Write(_message, _messageBinding));
        }

        private void OnEnable()
        {
            _statusBinding.Enable();
            _labelBinding.Enable();
            _messageBinding.Enable();
            RefreshMessage();
        }

        private void OnDisable()
        {
            _statusBinding.Disable();
            _labelBinding.Disable();
            _messageBinding.Disable();
        }

        public void SetMode(AccountButtonMode mode, bool interactable)
        {
            _mode = mode;
            bool visible = mode != AccountButtonMode.Hidden;
            RefreshGoogleIcon();
            if (_button != null)
            {
                _button.interactable = interactable;
                _button.gameObject.SetActive(visible);
            }

            if (_below != null)
            {
                Navigation navigation = _below.navigation;
                if (navigation.mode == Navigation.Mode.Explicit)
                {
                    navigation.selectOnUp = visible ? _button : _button != null ? _button.navigation.selectOnUp : null;
                    _below.navigation = navigation;
                }
            }

            string label = mode switch
            {
                AccountButtonMode.Checking => LocalizationKeys.AccountLabelChecking,
                AccountButtonMode.SignInGoogle => LocalizationKeys.AccountLabelSignInGoogle,
                AccountButtonMode.Cancel => LocalizationKeys.AccountLabelCancel,
                AccountButtonMode.Working => LocalizationKeys.AccountLabelWorking,
                AccountButtonMode.SignOut => LocalizationKeys.AccountLabelSignOut,
                _ => null
            };
            SetEntry(_labelEntry, label, _buttonLabel);
            UpdateStatusEntry();
            RefreshMessage();
        }

        public void SetProvider(AccountProvider provider)
        {
            _provider = provider;
            UpdateStatusEntry();
        }

        private void RefreshGoogleIcon()
        {
            if (_googleIcon != null)
            {
                _googleIcon.SetActive(_mode == AccountButtonMode.SignInGoogle);
            }
        }

        public void SetMessage(string key, bool isError)
        {
            _messageKey = key;
            _isError = isError;
            SetEntry(_messageEntry, key, _message);
            RefreshMessage();
        }

        private void UpdateStatusEntry()
        {
            string key = _mode == AccountButtonMode.Cancel ? LocalizationKeys.AccountStatusWaitingBrowser : _provider switch
            {
                AccountProvider.Anonymous => LocalizationKeys.AccountStatusGuest,
                AccountProvider.Google => LocalizationKeys.AccountStatusGoogle,
                _ => null
            };
            SetEntry(_statusEntry, _mode == AccountButtonMode.Hidden ? null : key, _status);
        }

        private static void SetEntry(LocalizedString entry, string key, TMP_Text target)
        {
            if (target != null)
            {
                target.enabled = !string.IsNullOrEmpty(key);
            }

            if (!string.IsNullOrEmpty(key) && entry.TableEntryReference.Key != key)
            {
                if (target != null)
                {
                    target.text = string.Empty;
                }

                entry.TableEntryReference = key;
            }
        }

        private void RefreshStatus() => Write(_status, _statusBinding);

        private void RefreshLabel() => Write(_buttonLabel, _labelBinding);

        private void RefreshMessage()
        {
            if (_message != null)
            {
                _message.enabled = _mode != AccountButtonMode.Hidden && !string.IsNullOrEmpty(_messageKey);
                if (_messageBinding != null)
                {
                    _message.color = _isError ? _errorColor : _infoColor;
                }
            }
        }

        private static void Write(TMP_Text target, LocalizedStringBinding binding)
        {
            if (target != null && binding?.Value != null)
            {
                target.text = binding.Value;
            }
        }
    }
}
