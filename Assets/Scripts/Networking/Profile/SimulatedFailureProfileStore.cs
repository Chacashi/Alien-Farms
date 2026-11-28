using System;
using System.Threading.Tasks;
using AlienFarms.Core;

namespace AlienFarms.Networking.Profile
{
    public sealed class SimulatedFailureProfileStore : IPlayerProfileStore
    {
        private readonly IPlayerProfileStore _inner;
        private readonly Func<bool> _simulate;

        public SimulatedFailureProfileStore(IPlayerProfileStore inner, Func<bool> simulate)
        {
            _inner = inner;
            _simulate = simulate;
        }

        public Task<ProfileStoreResult> LoadOwnAsync() => _simulate() ? Offline() : _inner.LoadOwnAsync();

        public Task<ProfileStoreResult> SaveOwnAsync(PlayerProfileRecord record, string writeLock)
            => _simulate() ? Offline() : _inner.SaveOwnAsync(record, writeLock);

        private static Task<ProfileStoreResult> Offline() =>
            Task.FromResult(ProfileStoreResult.Retryable(CloudSaveFailure.Offline));
    }
}
