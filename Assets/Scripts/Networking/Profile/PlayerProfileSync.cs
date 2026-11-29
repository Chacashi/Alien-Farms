using System;
using System.Threading;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Data;
using UnityEngine;

namespace AlienFarms.Networking.Profile
{
    public sealed class PlayerProfileSync : IDisposable
    {
        private const float MirrorTimeoutSeconds = 10f;

        private readonly IPlayerProfileStore _store;
        private readonly IPlayerNameGateway _names;
        private readonly ILegacyNameSource _legacy;
        private readonly OnlineSessionChannel _session;
        private readonly PlayerProfileChannel _channel;
        private readonly PlayerProfileSettings _settings;
        private readonly Func<string, bool> _isKnownAvatar;
        private readonly string _defaultAvatar;
        private readonly Action _republishName;
        private readonly Func<DateTime> _today;
        private readonly Func<float, CancellationToken, Task> _delay;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        private string _owner;
        private string _writeLock;
        private int _epoch;
        private int _ownerEpoch;
        private bool _started;
        private bool _disposed;
        private bool _loadStarted;
        private bool _mirroring;
        private string _pendingMirrorName;

        public PlayerProfileSync(IPlayerProfileStore store, IPlayerNameGateway names, ILegacyNameSource legacy,
            OnlineSessionChannel session, PlayerProfileChannel channel, PlayerProfileSettings settings,
            Func<string, bool> isKnownAvatar, string defaultAvatar, Action republishName = null,
            Func<DateTime> today = null, Func<float, CancellationToken, Task> delay = null)
        {
            _store = store;
            _names = names;
            _legacy = legacy;
            _session = session;
            _channel = channel;
            _settings = settings;
            _isKnownAvatar = isKnownAvatar;
            _defaultAvatar = defaultAvatar;
            _republishName = republishName;
            _today = today ?? (() => DateTime.Today);
            _delay = delay ?? ((seconds, token) => Task.Delay(TimeSpan.FromSeconds(seconds), token));
        }

        public void Start()
        {
            if (_started || _disposed)
            {
                return;
            }

            _started = true;
            _session.Changed += EvaluateOwner;
            _channel.SaveRequested += HandleSave;
            _channel.SkipFirstRunRequested += HandleSkip;
            _channel.ReloadRequested += HandleReload;
            _channel.SetUnavailable();
            EvaluateOwner();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _session.Changed -= EvaluateOwner;
            _channel.SaveRequested -= HandleSave;
            _channel.SkipFirstRunRequested -= HandleSkip;
            _channel.ReloadRequested -= HandleReload;
            _lifetime.Cancel();
            _lifetime.Dispose();
            if (_started)
            {
                _session.SetProfileIdentity(null, null);
                _channel.SetUnavailable();
            }
        }

        private void EvaluateOwner()
        {
            if (_disposed)
            {
                return;
            }

            string owner = string.IsNullOrEmpty(_session.LocalPlayerId) ? null : _session.LocalPlayerId;
            if (_owner != owner)
            {
                int epoch = ++_epoch;
                _owner = owner;
                _ownerEpoch++;
                _pendingMirrorName = null;
                _loadStarted = false;
                _mirroring = false;
                _writeLock = null;
                if (owner == null)
                {
                    _channel.SetUnavailable();
                }
                else
                {
                    _channel.SetLoading(owner);
                }

                if (!IsCurrent(epoch))
                {
                    return;
                }

                _session.SetProfileIdentity(null, null);
            }

            if (!_disposed && _owner != null && !_loadStarted
                && (_session.Status == OnlineSessionStatus.Ready || _session.Status == OnlineSessionStatus.InSession))
            {
                _loadStarted = true;
                _ = LoadAsync(_epoch);
            }
        }

        private void HandleReload()
        {
            if (CanEditNow())
            {
                int epoch = ++_epoch;
                _loadStarted = true;
                _channel.SetLoading(_owner);
                if (IsCurrent(epoch))
                {
                    _ = LoadAsync(epoch);
                }
            }
        }

        private void HandleSkip(string avatarId) => HandleSave(_channel.Profile
            .WithNickname(_channel.SuggestedNickname).WithAvatarId(avatarId));

        private void HandleSave(PlayerProfileData draft)
        {
            if (CanEditNow())
            {
                _ = SaveAsync(draft, _epoch);
            }
        }

        private bool CanEditNow()
        {
            if (_disposed || _owner == null)
            {
                return false;
            }

            if (_session.Status != OnlineSessionStatus.Ready)
            {
                _channel.SetSaveState(ProfileSaveState.Failed, ProfileErrorKeys.SignedOut);
                return false;
            }

            return true;
        }

        private async Task LoadAsync(int epoch)
        {
            try
            {
                float delaySeconds = _settings.RetryDelaySeconds;
                for (int attempt = 1; ; attempt++)
                {
                    ProfileStoreResult result = await LoadFromStoreAsync();
                    if (!IsCurrent(epoch))
                    {
                        return;
                    }

                    if (result.IsOk)
                    {
                        ApplyLoad(result, epoch);
                        return;
                    }

                    if (result.Outcome != ProfileStoreOutcome.RetryableError || attempt >= _settings.LoadAttempts)
                    {
                        _channel.SetFailed(ProfileErrorKeys.For(result.Failure));
                        return;
                    }

                    await _delay(Math.Max(delaySeconds, result.RetryAfter), _lifetime.Token);

                    if (!IsCurrent(epoch))
                    {
                        return;
                    }

                    delaySeconds *= 3f;
                }
            }
            catch (Exception exception)
            {
                if (IsCurrent(epoch))
                {
                    LogUnexpectedFailure("load", exception);
                    _channel.SetFailed(ProfileErrorKeys.Unknown);
                }
            }
        }

        private void ApplyLoad(in ProfileStoreResult result, int epoch)
        {
            _writeLock = result.WriteLock;
            if (result.Read == ProfileReadResult.NewerSchema)
            {
                _session.SetProfileIdentity(null, null);
                if (IsCurrent(epoch))
                {
                    _channel.SetReadOnly();
                }

                return;
            }

            bool missing = result.Read == ProfileReadResult.Missing;
            string suggestion = result.Read == ProfileReadResult.Ok ? null : SuggestName();
            PlayerProfileData profile = result.Read == ProfileReadResult.Ok
                ? result.Record.Profile
                : new PlayerProfileData(suggestion, null, null, _defaultAvatar, ProfileBirthday.None);
            _session.SetProfileIdentity(missing ? null : profile.Nickname, missing ? null : profile.AvatarId);
            if (IsCurrent(epoch))
            {
                if (_settings.LogProfile)
                {
                    Debug.Log($"[{nameof(PlayerProfileSync)}] Profile load completed ({result.Read}).");
                }

                _channel.SetLoaded(profile, !missing, suggestion);
            }
        }

        private string SuggestName()
        {
            string legacy = null;
            try
            {
                legacy = _legacy.Read();
            }
            catch (Exception)
            {
                Debug.LogWarning($"[{nameof(PlayerProfileSync)}] Could not read the legacy nickname.");
            }

            return ProfileNameSuggestion.Suggest(legacy, _names.PlayerName, _owner, _settings.NicknamePrefix, _settings.Limits);
        }

        private async Task SaveAsync(PlayerProfileData draft, int epoch)
        {
            try
            {
                await SaveCoreAsync(draft, epoch);
            }
            catch (Exception exception)
            {
                if (IsCurrent(epoch))
                {
                    LogUnexpectedFailure("save", exception);
                    _channel.SetSaveState(ProfileSaveState.Failed, ProfileErrorKeys.Unknown);
                }
            }
        }

        private static void LogUnexpectedFailure(string operation, Exception exception)
        {
            // Exception messages and inner exceptions may include player data.
            Debug.LogException(new InvalidOperationException(
                $"[{nameof(PlayerProfileSync)}] Unexpected profile {operation} failure ({exception.GetType().Name})."));
        }

        private async Task SaveCoreAsync(PlayerProfileData draft, int epoch)
        {
            ProfileLimits limits = _settings.Limits;
            DateTime today = _today();
            string error = PlayerProfileRules.Validate(draft, limits, today, _isKnownAvatar);
            if (error != null)
            {
                _channel.SetSaveState(ProfileSaveState.Failed, error);
                return;
            }

            var profile = new PlayerProfileData(PlayerProfileRules.SanitizeNickname(draft.Nickname),
                PlayerProfileRules.SanitizeText(draft.Description, limits.DescriptionMax),
                PlayerProfileRules.SanitizeText(draft.Status, limits.StatusMax),
                AvatarIdRules.Normalize(draft.AvatarId), draft.Birthday);
            var record = new PlayerProfileRecord(PlayerProfileCodec.CurrentVersion, profile, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

            _channel.SetSaveState(ProfileSaveState.Saving);
            if (!IsCurrent(epoch))
            {
                return;
            }

            if (_session.Status != OnlineSessionStatus.Ready)
            {
                _channel.SetSaveState(ProfileSaveState.Failed, ProfileErrorKeys.SignedOut);
                return;
            }

            ProfileStoreResult result = await SaveToStoreAsync(record);
            if (!IsCurrent(epoch))
            {
                return;
            }

            if (result.Outcome == ProfileStoreOutcome.Conflict)
            {
                ProfileStoreResult reload = await LoadFromStoreAsync();
                if (!IsCurrent(epoch))
                {
                    return;
                }

                if (!reload.IsOk)
                {
                    _channel.SetSaveState(ProfileSaveState.Failed, ProfileErrorKeys.For(reload.Failure));
                    return;
                }

                if (reload.Read == ProfileReadResult.NewerSchema)
                {
                    ApplyLoad(reload, epoch);
                    if (IsCurrent(epoch))
                    {
                        _channel.SetSaveState(ProfileSaveState.Failed, ProfileErrorKeys.NewerSchema);
                    }

                    return;
                }

                _writeLock = reload.WriteLock;
                if (_session.Status != OnlineSessionStatus.Ready)
                {
                    _channel.SetSaveState(ProfileSaveState.Failed, ProfileErrorKeys.SignedOut);
                    return;
                }

                result = await SaveToStoreAsync(record);
                if (!IsCurrent(epoch))
                {
                    return;
                }
            }

            if (!result.IsOk)
            {
                _channel.SetSaveState(ProfileSaveState.Failed, ProfileErrorKeys.For(result.Failure));
                return;
            }

            _writeLock = result.WriteLock;
            _session.SetProfileIdentity(profile.Nickname, profile.AvatarId);
            if (!IsCurrent(epoch))
            {
                return;
            }

            _channel.SetLoaded(profile, true);
            if (!IsCurrent(epoch))
            {
                return;
            }

            try
            {
                _legacy.Clear();
            }
            catch (Exception)
            {
                Debug.LogWarning($"[{nameof(PlayerProfileSync)}] Could not clear the legacy nickname.");
            }

            _channel.SetSaveState(ProfileSaveState.Saved);
            if (IsCurrent(epoch) && _settings.MirrorNameToUgs)
            {
                _pendingMirrorName = UgsPlayerNameRules.FromNickname(_channel.Profile.Nickname);
                if (!_mirroring)
                {
                    _ = MirrorNamesAsync(_ownerEpoch);
                }
            }
        }

        private async Task MirrorNamesAsync(int ownerEpoch)
        {
            // Coalesce queued names while Cloud Save and editing remain independent.
            _mirroring = true;
            while (IsCurrentOwner(ownerEpoch) && _pendingMirrorName != null)
            {
                string name = _pendingMirrorName;
                _pendingMirrorName = null;
                try
                {
                    if (name == UgsPlayerNameRules.BaseOf(_names.PlayerName))
                    {
                        continue;
                    }

                    if (await TryMirrorNameAsync(name, ownerEpoch) && IsCurrentOwner(ownerEpoch))
                    {
                        _republishName?.Invoke();
                    }
                }
                catch (Exception)
                {
                    if (IsCurrentOwner(ownerEpoch))
                    {
                        Debug.LogWarning($"[{nameof(PlayerProfileSync)}] Could not update the UGS player name.");
                    }
                }
            }

            if (IsCurrentOwner(ownerEpoch))
            {
                _mirroring = false;
            }
        }

        private async Task<bool> TryMirrorNameAsync(string name, int ownerEpoch)
        {
            Task<bool> update = UpdateNameAsync(name, ownerEpoch);
            if (!update.IsCompleted && IsCurrentOwner(ownerEpoch))
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
                Task delay = _delay(MirrorTimeoutSeconds, timeout.Token);
                if (await Task.WhenAny(update, delay) != update)
                {
                    await delay;
                    if (IsCurrentOwner(ownerEpoch))
                    {
                        Debug.LogWarning($"[{nameof(PlayerProfileSync)}] Updating the UGS player name timed out.");
                    }

                    return false;
                }

                timeout.Cancel();
            }

            return await update;
        }

        private async Task<bool> UpdateNameAsync(string name, int ownerEpoch)
        {
            try
            {
                await _names.UpdatePlayerNameAsync(name);
                return true;
            }
            catch (Exception)
            {
                if (IsCurrentOwner(ownerEpoch))
                {
                    Debug.LogWarning($"[{nameof(PlayerProfileSync)}] Could not update the UGS player name.");
                }

                return false;
            }
        }

        private bool IsCurrentOwner(int ownerEpoch) => !_disposed && ownerEpoch == _ownerEpoch
            && _owner == _session.LocalPlayerId;

        private bool IsCurrent(int epoch) => !_disposed && epoch == _epoch
            && (_owner ?? string.Empty) == (_session.LocalPlayerId ?? string.Empty);

        private async Task<ProfileStoreResult> LoadFromStoreAsync()
        {
            try
            {
                return await _store.LoadOwnAsync();
            }
            catch (Exception)
            {
                return ProfileStoreResult.Failed();
            }
        }

        private async Task<ProfileStoreResult> SaveToStoreAsync(PlayerProfileRecord record)
        {
            try
            {
                return await _store.SaveOwnAsync(record, _writeLock);
            }
            catch (Exception)
            {
                return ProfileStoreResult.Failed();
            }
        }
    }
}
