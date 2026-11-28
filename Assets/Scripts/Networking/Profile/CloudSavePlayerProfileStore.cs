using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Networking.Persistence;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.CloudSave.Models.Data.Player;
using PlayerSaveOptions = Unity.Services.CloudSave.Models.Data.Player.SaveOptions;

namespace AlienFarms.Networking.Profile
{
    public sealed class CloudSavePlayerProfileStore : IPlayerProfileStore
    {
        private static readonly HashSet<string> Keys = new HashSet<string> { PlayerProfileCodec.Key };

        private readonly ProfileLimits _limits;
        private readonly AvatarCatalog _avatars;
        private readonly Func<DateTime> _today;

        public CloudSavePlayerProfileStore(ProfileLimits limits, AvatarCatalog avatars, Func<DateTime> today = null)
        {
            _limits = limits;
            _avatars = avatars;
            _today = today ?? (() => DateTime.Today);
        }

        public async Task<ProfileStoreResult> LoadOwnAsync()
        {
            try
            {
                Dictionary<string, Item> items = await CloudSaveService.Instance.Data.Player.LoadAsync(
                    Keys, new LoadOptions(new DefaultReadAccessClassOptions()));
                if (!items.TryGetValue(PlayerProfileCodec.Key, out Item item))
                {
                    return ProfileStoreResult.Loaded(ProfileReadResult.Missing, default, null);
                }

                return Decode(item);
            }
            catch (Exception exception)
            {
                return FromException(exception);
            }
        }

        public async Task<ProfileStoreResult> SaveOwnAsync(PlayerProfileRecord record, string writeLock)
        {
            try
            {
                var fields = new Dictionary<string, object>();
                PlayerProfileCodec.Write(record, fields);
                var data = new Dictionary<string, SaveItem> { [PlayerProfileCodec.Key] = new SaveItem(fields, writeLock) };
                Dictionary<string, string> locks = await CloudSaveService.Instance.Data.Player.SaveAsync(
                    data, new PlayerSaveOptions(new DefaultWriteAccessClassOptions()));
                return locks.TryGetValue(PlayerProfileCodec.Key, out string newLock)
                    ? ProfileStoreResult.Saved(newLock)
                    : ProfileStoreResult.Failed();
            }
            catch (Exception exception)
            {
                return FromException(exception);
            }
        }

        private ProfileStoreResult Decode(Item item)
        {
            Dictionary<string, object> fields;
            try
            {
                fields = item.Value.GetAs<Dictionary<string, object>>();
            }
            catch (Exception)
            {
                return ProfileStoreResult.Loaded(ProfileReadResult.Corrupt, default, item?.WriteLock);
            }

            if (fields == null)
            {
                return ProfileStoreResult.Loaded(ProfileReadResult.Corrupt, default, item.WriteLock);
            }

            ProfileReadResult read = PlayerProfileCodec.Read(fields, _limits, _today(), _avatars.Contains,
                _avatars.DefaultId, out PlayerProfileRecord record);
            return ProfileStoreResult.Loaded(read, record, item.WriteLock);
        }

        private static ProfileStoreResult FromException(Exception exception)
        {
            switch (exception)
            {
                case CloudSaveConflictException _:
                    return ProfileStoreResult.Conflict();
                case CloudSaveRateLimitedException rateLimited:
                    return ProfileStoreResult.Retryable(CloudSaveFailure.RateLimited, rateLimited.RetryAfter);
                case CloudSaveException cloudSave:
                    CloudSaveFailure failure = CloudSaveErrorRules.Classify(cloudSave.Reason);
                    return CloudSaveErrorRules.IsRetryable(cloudSave.Reason)
                        ? ProfileStoreResult.Retryable(failure)
                        : ProfileStoreResult.Failed(failure);
                default:
                    return ProfileStoreResult.Failed();
            }
        }
    }
}
