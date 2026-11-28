using System;
using System.Collections.Generic;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "PlayerProfileChannel", menuName = "Alien Farms/Profile/Player Profile Channel (Runtime)")]
    public sealed class PlayerProfileChannel : ScriptableObject
    {
        private static int s_generation;

        [NonSerialized] private int _generation = -1;
        [NonSerialized] private string _ownerId;
        [NonSerialized] private ProfileLoadState _loadState;
        [NonSerialized] private ProfileSaveState _saveState;
        [NonSerialized] private PlayerProfileData _profile;
        [NonSerialized] private bool _hasCloudProfile;
        [NonSerialized] private readonly HashSet<string> _dismissedOwners = new HashSet<string>();
        [NonSerialized] private string _suggestedNickname;
        [NonSerialized] private string _lastErrorKey;
        [NonSerialized] private string _lastInfoKey;

        public event Action Changed;
        public event Action<PlayerProfileData> SaveRequested;
        public event Action<string> SkipFirstRunRequested;
        public event Action ReloadRequested;

        public string OwnerId => IsCurrent ? _ownerId : null;
        public ProfileLoadState LoadState => IsCurrent ? _loadState : ProfileLoadState.Unavailable;
        public ProfileSaveState SaveState => IsCurrent ? _saveState : ProfileSaveState.Idle;
        public bool HasCloudProfile => IsCurrent && _hasCloudProfile;
        public PlayerProfileData Profile => IsCurrent ? _profile : default;
        public string SuggestedNickname => IsCurrent ? _suggestedNickname : null;
        public bool NeedsFirstRun => LoadState == ProfileLoadState.Loaded && !HasCloudProfile && !_dismissedOwners.Contains(_ownerId);
        public bool IsEditable => LoadState == ProfileLoadState.Loaded && SaveState != ProfileSaveState.Saving;
        public string LastErrorKey => IsCurrent ? _lastErrorKey : null;
        public string LastInfoKey => IsCurrent ? _lastInfoKey : null;

        private bool IsCurrent => _generation == s_generation;

        private void OnEnable() => hideFlags |= HideFlags.DontUnloadUnusedAsset;

        public bool RequestSave(in PlayerProfileData data)
        {
            if (!CanDispatch(SaveRequested != null))
            {
                return false;
            }

            SaveRequested.Invoke(data);
            return true;
        }

        public bool RequestSkipFirstRun(string avatarId = null)
        {
            bool canDispatch = CanDispatch(SkipFirstRunRequested != null);
            if (!NeedsFirstRun || SaveState == ProfileSaveState.Saving)
            {
                return false;
            }

            string owner = _ownerId;
            if (canDispatch)
            {
                SkipFirstRunRequested.Invoke(avatarId ?? _profile.AvatarId);
            }

            if (OwnerId == owner)
            {
                DismissFirstRun();
            }

            return canDispatch;
        }

        public bool RequestReload()
        {
            if (!CanDispatch(ReloadRequested != null, allowReload: true))
            {
                return false;
            }

            ReloadRequested.Invoke();
            return true;
        }

        public void SetUnavailable() => Reset(null, ProfileLoadState.Unavailable);
        public void SetLoading(string ownerId) => Reset(ownerId, ProfileLoadState.Loading);

        public void SetLoaded(in PlayerProfileData data, bool hasCloudProfile, string suggestedNickname = null)
        {
            _loadState = ProfileLoadState.Loaded;
            _profile = data;
            _hasCloudProfile = hasCloudProfile;
            _suggestedNickname = suggestedNickname;
            _lastErrorKey = null;
            Changed?.Invoke();
        }

        public void SetFailed(string errorKey) => SetLoadFailure(ProfileLoadState.Failed, errorKey);
        public void SetReadOnly() => SetLoadFailure(ProfileLoadState.ReadOnly, ProfileErrorKeys.NewerSchema);

        public void SetSaveState(ProfileSaveState state, string errorKey = null)
        {
            _saveState = state;
            _lastErrorKey = errorKey;
            _lastInfoKey = state == ProfileSaveState.Saved ? ProfileErrorKeys.Saved : null;
            Changed?.Invoke();
        }

        public void DismissFirstRun()
        {
            if (IsCurrent && _ownerId != null && _dismissedOwners.Add(_ownerId))
            {
                Changed?.Invoke();
            }
        }

        public void SetInfo(string infoKey)
        {
            if (_lastInfoKey != infoKey)
            {
                _lastInfoKey = infoKey;
                Changed?.Invoke();
            }
        }

        private void Reset(string ownerId, ProfileLoadState state)
        {
            if (!IsCurrent)
            {
                _dismissedOwners.Clear();
            }

            _generation = s_generation;
            _ownerId = ownerId;
            _loadState = state;
            _saveState = ProfileSaveState.Idle;
            _profile = default;
            _hasCloudProfile = false;
            _suggestedNickname = null;
            _lastErrorKey = null;
            _lastInfoKey = null;
            Changed?.Invoke();
        }

        private void SetLoadFailure(ProfileLoadState state, string errorKey)
        {
            _loadState = state;
            _lastErrorKey = errorKey;
            Changed?.Invoke();
        }

        private bool CanDispatch(bool hasListener, bool allowReload = false)
        {
            string key;
            if (!hasListener)
            {
                key = ProfileErrorKeys.NotConfigured;
            }
            else if (LoadState == ProfileLoadState.ReadOnly)
            {
                key = ProfileErrorKeys.NewerSchema;
            }
            else if (SaveState == ProfileSaveState.Saving || LoadState == ProfileLoadState.Loading)
            {
                key = ProfileErrorKeys.Busy;
            }
            else if (LoadState == ProfileLoadState.Unavailable)
            {
                key = ProfileErrorKeys.SignedOut;
            }
            else if (!allowReload && LoadState != ProfileLoadState.Loaded)
            {
                key = LastErrorKey ?? ProfileErrorKeys.Unavailable;
            }
            else
            {
                return true;
            }

            if (!IsCurrent)
            {
                Reset(null, ProfileLoadState.Unavailable);
            }

            if (_lastErrorKey != key)
            {
                _lastErrorKey = key;
                Changed?.Invoke();
            }

            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_generation++;
    }
}
