using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class ProfileSummaryView : MonoBehaviour
    {
        [SerializeField] private Image _avatar;
        [SerializeField] private TMP_Text _signedInAs;
        [SerializeField] private TMP_Text _state;
        [SerializeField] private Button _editButton;

        private readonly LocalizedString _nameEntry = new LocalizedString(LocalizationKeys.UiTable, LocalizationKeys.OnlineHubSignedInAs);
        private readonly LocalizedString _stateEntry = new LocalizedString(LocalizationKeys.UiTable, LocalizationKeys.ProfileStateLoading);
        private LocalizedStringBinding _nameBinding;
        private LocalizedStringBinding _stateBinding;
        private string _displayName;
        private string _stateKey;
        private string _boundStateKey = LocalizationKeys.ProfileStateLoading;

        private void Awake()
        {
            _nameBinding = new LocalizedStringBinding(_nameEntry, RefreshName);
            _stateBinding = new LocalizedStringBinding(_stateEntry, RefreshState);
            _signedInAs.richText = false;
        }

        private void OnEnable()
        {
            _nameBinding.Enable();
            _stateBinding.Enable();
        }

        private void OnDisable()
        {
            _nameBinding.Disable();
            _stateBinding.Disable();
        }

        public void Render(string displayName, Sprite avatar, string stateKey, bool canOpen)
        {
            _displayName = displayName;
            _avatar.sprite = avatar;
            _avatar.enabled = avatar != null;
            _signedInAs.gameObject.SetActive(!string.IsNullOrEmpty(displayName));
            RefreshName();
            _state.gameObject.SetActive(!string.IsNullOrEmpty(stateKey));
            if (_stateKey != stateKey)
            {
                _stateKey = stateKey;
                if (!string.IsNullOrEmpty(stateKey))
                {
                    _state.text = string.Empty;
                    if (_boundStateKey == stateKey)
                    {
                        RefreshState();
                    }
                    else
                    {
                        _boundStateKey = stateKey;
                        _stateEntry.TableEntryReference = stateKey;
                    }
                }
            }

            _editButton.interactable = canOpen;
        }

        private void RefreshName()
        {
            if (_nameBinding.Value != null && !string.IsNullOrEmpty(_displayName))
            {
                _signedInAs.SetText(string.Format(_nameBinding.Value, _displayName));
            }
        }

        private void RefreshState()
        {
            if (_stateBinding.Value != null)
            {
                _state.SetText(_stateBinding.Value);
            }
        }

        private void OnValidate()
        {
            if (_avatar == null || _signedInAs == null || _state == null || _editButton == null)
            {
                Debug.LogWarning($"[{nameof(ProfileSummaryView)}] Missing avatar, name, state or edit button.", this);
            }
        }
    }
}
