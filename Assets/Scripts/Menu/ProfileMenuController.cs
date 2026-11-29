using System;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.UI;
using UnityEngine;

namespace AlienFarms.Menu
{
    [DisallowMultipleComponent]
    public sealed class ProfileMenuController : MonoBehaviour
    {
        [Header("Profile")]
        [SerializeField, Tooltip("Runtime channel for profile state and requests.")] private PlayerProfileChannel _profile;
        [SerializeField, Tooltip("Validation limits and profile configuration.")] private PlayerProfileSettings _settings;
        [SerializeField, Tooltip("Catalog of selectable profile avatars.")] private AvatarCatalog _catalog;
        [Header("Menu")]
        [SerializeField, Tooltip("Profile panel and its controls.")] private ProfilePanelView _view;
        [SerializeField, Tooltip("Online menu that owns the profile screen.")] private OnlineMenuController _online;

        private ProfileDraft _draft;
        private string _ownerId;
        private string _validationError;
        private bool _awaitingSave;
        private ProfileScreenMode _mode;

        public event Action CloseRequested;

        public GameObject FirstSelected => _view.FirstSelected;

        private void OnEnable()
        {
            _view.SaveRequested += Save;
            _view.SkipRequested += Skip;
            _view.BackRequested += Back;
            _view.RetryRequested += Retry;
            _view.Avatars.Chosen += ChooseAvatar;
            _view.Day.Stepped += StepDay;
            _view.Month.Stepped += StepMonth;
            _view.Year.Stepped += StepYear;
            _view.NoBirthday.onValueChanged.AddListener(SetNoBirthday);
        }

        private void OnDisable()
        {
            _view.SaveRequested -= Save;
            _view.SkipRequested -= Skip;
            _view.BackRequested -= Back;
            _view.RetryRequested -= Retry;
            _view.Avatars.Chosen -= ChooseAvatar;
            _view.Day.Stepped -= StepDay;
            _view.Month.Stepped -= StepMonth;
            _view.Year.Stepped -= StepYear;
            _view.NoBirthday.onValueChanged.RemoveListener(SetNoBirthday);
            Clear();
        }

        public void Clear()
        {
            _mode = ProfileScreenMode.None;
            _ownerId = null;
            _draft = null;
            _awaitingSave = false;
            _validationError = null;
        }

        public bool ConsumeSaveSuccess()
        {
            if (!_awaitingSave || !_online.OwnsProfile || _ownerId != _profile.OwnerId)
            {
                return false;
            }

            if (_profile.SaveState == ProfileSaveState.Saved)
            {
                _awaitingSave = false;
                return true;
            }

            if (_profile.SaveState != ProfileSaveState.Saving)
            {
                _awaitingSave = false;
            }

            return false;
        }

        public void Render(ProfileScreenMode mode)
        {
            string ownerId = _online.OwnsProfile ? _profile.OwnerId : null;
            if (_mode != mode || _ownerId != ownerId)
            {
                Clear();
                _mode = mode;
                _ownerId = ownerId;
                _view.SetFields(default, _settings.Limits);
            }

            ProfileLoadState loadState = ownerId != null ? _profile.LoadState : ProfileLoadState.Unavailable;
            if (_draft == null && loadState == ProfileLoadState.Loaded)
            {
                _draft = new ProfileDraft(_profile.Profile, _profile.SuggestedNickname, _catalog.DefaultId);
                _view.SetFields(_draft.ToData(DateTime.Today, _settings.Limits.MinBirthYear), _settings.Limits);
            }

            bool saving = ownerId != null && _profile.SaveState == ProfileSaveState.Saving;
            bool loading = loadState == ProfileLoadState.Loading;
            bool canRetry = loadState == ProfileLoadState.Failed;
            string message = saving ? LocalizationKeys.ProfileStateSaving
                : loading ? LocalizationKeys.ProfileStateLoading
                : ownerId == null || canRetry ? LocalizationKeys.ProfileStateOffline
                : _validationError ?? _profile.LastErrorKey
                    ?? (loadState == ProfileLoadState.Loaded ? _profile.LastInfoKey : LocalizationKeys.ProfileStateOffline);
            _view.Render(mode, CanEdit, loading, saving, canRetry, message);
            RenderChoices();
        }

        public bool HandleCancel()
        {
            if (!_view.ConsumeTextCancel() && !IsSavingOwnProfile)
            {
                if (_mode == ProfileScreenMode.FirstRun)
                {
                    Skip();
                }
                else
                {
                    Back();
                }
            }

            return true;
        }

        private bool CanInteract => _mode != ProfileScreenMode.None && _online.IsProfileCurrent;
        private bool HasCurrentOwner => _online.OwnsProfile && _ownerId == _profile.OwnerId;
        private bool IsSavingOwnProfile => HasCurrentOwner && _profile.SaveState == ProfileSaveState.Saving;
        private bool CanEdit => CanInteract && HasCurrentOwner && _draft != null && _profile.IsEditable;

        private void Save()
        {
            if (!CanEdit)
            {
                return;
            }

            _draft.Nickname = _view.Nickname;
            if (_mode == ProfileScreenMode.Edit)
            {
                _draft.Description = _view.Description;
                _draft.Status = _view.Status;
            }

            DateTime today = DateTime.Today;
            ProfileLimits limits = _settings.Limits;
            PlayerProfileData data = _draft.ToData(today, limits.MinBirthYear);
            _validationError = PlayerProfileRules.Validate(data, limits, today, _catalog.Contains);
            if (_validationError == null)
            {
                _awaitingSave = _profile.RequestSave(data);
            }

            _online.RefreshProfile();
        }

        private void Skip()
        {
            if (CanEdit && _mode == ProfileScreenMode.FirstRun)
            {
                _validationError = null;
                _profile.RequestSkipFirstRun(_draft.AvatarId);
                CloseRequested?.Invoke();
            }
        }

        private void Back()
        {
            if (CanInteract && _mode == ProfileScreenMode.Edit && !IsSavingOwnProfile)
            {
                CloseRequested?.Invoke();
            }
        }

        private void Retry()
        {
            if (CanInteract && HasCurrentOwner && _profile.LoadState == ProfileLoadState.Failed)
            {
                _validationError = null;
                _profile.RequestReload();
                _online.RefreshProfile();
            }
        }

        private void ChooseAvatar(string id)
        {
            if (CanEdit && _catalog.Contains(id))
            {
                _draft.AvatarId = id;
                RenderChoices();
            }
        }

        private void SetNoBirthday(bool noBirthday)
        {
            if (CanEdit)
            {
                _draft.HasBirthday = !noBirthday;
                RenderBirthday();
            }
        }

        private void StepDay(int step)
        {
            if (CanEdit && _draft.HasBirthday)
            {
                _draft.StepDay(step, DateTime.Today, _settings.Limits.MinBirthYear);
                RenderBirthday();
            }
        }

        private void StepMonth(int step)
        {
            if (CanEdit && _draft.HasBirthday)
            {
                _draft.StepMonth(step, DateTime.Today, _settings.Limits.MinBirthYear);
                RenderBirthday();
            }
        }

        private void StepYear(int step)
        {
            if (CanEdit && _draft.HasBirthday)
            {
                _draft.StepYear(step, DateTime.Today, _settings.Limits.MinBirthYear);
                RenderBirthday();
            }
        }

        private void RenderChoices()
        {
            _view.RenderAvatars(_catalog, _draft?.AvatarId, CanEdit);
            RenderBirthday();
        }

        private void RenderBirthday()
        {
            ProfileBirthday date = _draft?.GetBirthday(DateTime.Today, _settings.Limits.MinBirthYear) ?? ProfileBirthday.None;
            _view.RenderBirthday(date, _draft?.HasBirthday == true, CanEdit);
        }

        private void OnValidate()
        {
            if (_profile == null || _settings == null || _catalog == null || _view == null || _online == null)
            {
                Debug.LogWarning($"[{nameof(ProfileMenuController)}] Missing profile channels, settings, catalog, view or online menu.", this);
            }
        }
    }
}
