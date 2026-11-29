using System;
using AlienFarms.Core;
using AlienFarms.Data;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class ProfilePanelView : MonoBehaviour
    {
        [Header("Profile")]
        [SerializeField, Tooltip("Localized panel title.")] private TMP_Text _title;
        [SerializeField, Tooltip("Welcome message shown during first run.")] private GameObject _firstRunSubtitle;
        [SerializeField, Tooltip("Nickname input used in both modes.")] private TMP_InputField _nickname;
        [SerializeField, Tooltip("Prebuilt grid of avatar options.")] private AvatarGridView _avatars;
        [Header("Details")]
        [SerializeField, Tooltip("Group hidden during first run.")] private GameObject _detailsRoot;
        [SerializeField, Tooltip("Editable profile description.")] private TMP_InputField _description;
        [SerializeField, Tooltip("Editable profile status.")] private TMP_InputField _status;
        [SerializeField, Tooltip("Birthday day selector.")] private StepperSelector _day;
        [SerializeField, Tooltip("Birthday month selector.")] private StepperSelector _month;
        [SerializeField, Tooltip("Birthday year selector.")] private StepperSelector _year;
        [SerializeField, Tooltip("Toggle to omit the birthday.")] private Toggle _noBirthday;
        [Header("Actions")]
        [SerializeField, Tooltip("Confirms first run or saves profile edits.")] private Button _save;
        [SerializeField, Tooltip("Localized label on the save button.")] private TMP_Text _saveLabel;
        [SerializeField, Tooltip("Dismisses first run and saves the suggested nickname.")] private Button _skip;
        [SerializeField, Tooltip("Returns from profile editing.")] private Button _back;
        [SerializeField, Tooltip("Retries a failed profile load.")] private Button _retry;
        [Header("Feedback")]
        [SerializeField, Tooltip("Localized profile feedback.")] private TMP_Text _message;
        [SerializeField, Tooltip("Indicator shown while the profile loads.")] private GameObject _loading;

        private readonly LocalizedString _titleEntry = new LocalizedString(LocalizationKeys.UiTable, LocalizationKeys.ProfileTitleEdit);
        private readonly LocalizedString _saveEntry = new LocalizedString(LocalizationKeys.UiTable, LocalizationKeys.ProfileButtonSave);
        private readonly LocalizedString _messageEntry = new LocalizedString(LocalizationKeys.UiTable, LocalizationKeys.ProfileStateLoading);
        private LocalizedStringBinding _titleBinding;
        private LocalizedStringBinding _saveBinding;
        private LocalizedStringBinding _messageBinding;
        private int _minNickname;
        private int _endEditFrame = -2;
        private string _messageKey;
        private string _boundMessageKey = LocalizationKeys.ProfileStateLoading;
        private ProfileScreenMode _mode;
        private Navigation _saveNavigation;
        private Navigation _skipNavigation;
        private Navigation _nicknameNavigation;
        private Navigation _descriptionNavigation;

        public event Action SaveRequested;
        public event Action SkipRequested;
        public event Action BackRequested;
        public event Action RetryRequested;
        public AvatarGridView Avatars => _avatars;
        public StepperSelector Day => _day;
        public StepperSelector Month => _month;
        public StepperSelector Year => _year;
        public Toggle NoBirthday => _noBirthday;
        public string Nickname => _nickname.text;
        public string Description => _description.text;
        public string Status => _status.text;

        public GameObject FirstSelected => _nickname.interactable ? _nickname.gameObject
            : _retry.gameObject.activeInHierarchy ? _retry.gameObject
            : _back.interactable && _back.gameObject.activeInHierarchy ? _back.gameObject : null;

        private void Awake()
        {
            _titleBinding = new LocalizedStringBinding(_titleEntry, RefreshTitle);
            _saveBinding = new LocalizedStringBinding(_saveEntry, RefreshSaveLabel);
            _messageBinding = new LocalizedStringBinding(_messageEntry, RefreshMessage);
            _saveNavigation = _save.navigation;
            _skipNavigation = _skip.navigation;
            _nicknameNavigation = _nickname.navigation;
            _descriptionNavigation = _description.navigation;
            _nickname.characterLimit = DisplayNameSanitizer.MaxTypedLength;
            _nickname.shouldActivateOnSelect = false;
            _description.shouldActivateOnSelect = false;
            _status.shouldActivateOnSelect = false;
        }

        private void OnEnable()
        {
            _titleBinding.Enable();
            _saveBinding.Enable();
            _messageBinding.Enable();
            _nickname.onEndEdit.AddListener(EndEdit);
            _description.onEndEdit.AddListener(EndEdit);
            _status.onEndEdit.AddListener(EndEdit);
            _save.onClick.AddListener(Save);
            _skip.onClick.AddListener(Skip);
            _back.onClick.AddListener(Back);
            _retry.onClick.AddListener(Retry);
        }

        private void OnDisable()
        {
            _titleBinding.Disable();
            _saveBinding.Disable();
            _messageBinding.Disable();
            _nickname.onEndEdit.RemoveListener(EndEdit);
            _description.onEndEdit.RemoveListener(EndEdit);
            _status.onEndEdit.RemoveListener(EndEdit);
            _save.onClick.RemoveListener(Save);
            _skip.onClick.RemoveListener(Skip);
            _back.onClick.RemoveListener(Back);
            _retry.onClick.RemoveListener(Retry);
            _endEditFrame = -2;
        }

        public void SetFields(in PlayerProfileData data, in ProfileLimits limits)
        {
            _minNickname = limits.MinNickname;
            _description.characterLimit = limits.DescriptionMax;
            _status.characterLimit = limits.StatusMax;
            _nickname.SetTextWithoutNotify(data.Nickname ?? string.Empty);
            _description.SetTextWithoutNotify(data.Description ?? string.Empty);
            _status.SetTextWithoutNotify(data.Status ?? string.Empty);
        }

        public void Render(ProfileScreenMode mode, bool editable, bool loading, bool saving, bool canRetry, string messageKey)
        {
            bool firstRun = mode == ProfileScreenMode.FirstRun;
            if (_mode != mode)
            {
                _mode = mode;
                _titleEntry.TableEntryReference = firstRun ? LocalizationKeys.ProfileTitleFirstRun : LocalizationKeys.ProfileTitleEdit;
                _saveEntry.TableEntryReference = firstRun ? LocalizationKeys.ProfileButtonConfirm : LocalizationKeys.ProfileButtonSave;
            }

            _firstRunSubtitle.SetActive(firstRun);
            _detailsRoot.SetActive(!firstRun);
            _nickname.interactable = editable;
            _description.interactable = editable;
            _status.interactable = editable;
            _save.interactable = editable;
            _skip.gameObject.SetActive(firstRun);
            _skip.interactable = editable;
            _back.gameObject.SetActive(!firstRun);
            _back.interactable = !saving;
            _retry.gameObject.SetActive(canRetry);
            _loading.SetActive(loading);
            _message.gameObject.SetActive(!string.IsNullOrEmpty(messageKey));
            if (_messageKey != messageKey)
            {
                _messageKey = messageKey;
                if (!string.IsNullOrEmpty(messageKey))
                {
                    _message.text = string.Empty;
                    if (_boundMessageKey == messageKey)
                    {
                        RefreshMessage();
                    }
                    else
                    {
                        _boundMessageKey = messageKey;
                        _messageEntry.TableEntryReference = messageKey;
                    }
                }
            }
        }

        public void RenderAvatars(AvatarCatalog catalog, string avatarId, bool editable)
        {
            bool firstRun = _mode == ProfileScreenMode.FirstRun;
            Selectable below = firstRun ? _save : _description;
            _avatars.Render(catalog, avatarId, editable, below);

            Navigation nickname = _nicknameNavigation;
            nickname.selectOnDown = _avatars.FirstVisible != null ? _avatars.FirstVisible : below;
            _nickname.navigation = nickname;

            Navigation description = _descriptionNavigation;
            if (description.selectOnUp == null || !description.selectOnUp.gameObject.activeInHierarchy)
            {
                Selectable lastRow = _avatars.FirstInLastRow();
                description.selectOnUp = lastRow != null ? lastRow : _nickname;
            }

            _description.navigation = description;

            Navigation save = _saveNavigation;
            Navigation skip = _skipNavigation;
            if (firstRun)
            {
                save.mode = Navigation.Mode.Explicit;
                skip.mode = Navigation.Mode.Explicit;
                Selectable lastRow = _avatars.FirstInLastRow();
                save.selectOnUp = lastRow != null ? lastRow : _nickname;
                lastRow = _avatars.LastVisible;
                skip.selectOnUp = lastRow != null ? lastRow : _nickname;
            }

            _save.navigation = save;
            _skip.navigation = skip;
        }

        public void RenderBirthday(ProfileBirthday date, bool hasBirthday, bool editable)
        {
            _noBirthday.SetIsOnWithoutNotify(!hasBirthday);
            _noBirthday.interactable = editable;
            bool showDate = hasBirthday && date.IsSet;
            bool canStep = editable && showDate;
            _day.Render(showDate ? date.Day : null, canStep);
            _month.Render(showDate ? date.Month : null, canStep);
            _year.Render(showDate ? date.Year : null, canStep);
        }

        public bool ConsumeTextCancel()
        {
            TMP_InputField field = _nickname.isFocused ? _nickname
                : _description.isFocused ? _description
                : _status.isFocused ? _status : null;
            if (field != null)
            {
                field.DeactivateInputField();
                return true;
            }

            return Time.frameCount - _endEditFrame <= 1;
        }

        private void RefreshTitle() => Write(_title, _titleBinding.Value);
        private void RefreshSaveLabel() => Write(_saveLabel, _saveBinding.Value);

        private void RefreshMessage()
        {
            string value = _messageBinding.Value;
            if (value != null && _messageKey == LocalizationKeys.ProfileErrorNicknameShort)
            {
                value = string.Format(value, _minNickname);
            }

            Write(_message, value);
        }

        private static void Write(TMP_Text label, string value)
        {
            if (value != null)
            {
                label.SetText(value);
            }
        }

        private void EndEdit(string text) => _endEditFrame = Time.frameCount;
        private void Save() => SaveRequested?.Invoke();
        private void Skip() => SkipRequested?.Invoke();
        private void Back() => BackRequested?.Invoke();
        private void Retry() => RetryRequested?.Invoke();

        private void OnValidate()
        {
            if (_title == null || _firstRunSubtitle == null || _nickname == null || _avatars == null
                || _detailsRoot == null || _description == null || _status == null || _day == null || _month == null
                || _year == null || _noBirthday == null || _save == null || _saveLabel == null || _skip == null
                || _back == null || _retry == null || _message == null || _loading == null)
            {
                Debug.LogWarning($"[{nameof(ProfilePanelView)}] Assign all profile panel controls and roots.", this);
            }
        }
    }
}
