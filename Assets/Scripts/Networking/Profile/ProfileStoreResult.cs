using AlienFarms.Core;

namespace AlienFarms.Networking.Profile
{
    public readonly struct ProfileStoreResult
    {
        private ProfileStoreResult(ProfileStoreOutcome outcome, ProfileReadResult read, PlayerProfileRecord record,
            string writeLock, CloudSaveFailure failure, float retryAfter)
        {
            Outcome = outcome;
            Read = read;
            Record = record;
            WriteLock = writeLock;
            Failure = failure;
            RetryAfter = retryAfter;
        }

        public ProfileStoreOutcome Outcome { get; }
        public ProfileReadResult Read { get; }
        public PlayerProfileRecord Record { get; }
        public string WriteLock { get; }
        public CloudSaveFailure Failure { get; }
        public float RetryAfter { get; }
        public bool IsOk => Outcome == ProfileStoreOutcome.Ok;

        public static ProfileStoreResult Loaded(ProfileReadResult read, PlayerProfileRecord record, string writeLock)
            => new ProfileStoreResult(ProfileStoreOutcome.Ok, read, record, writeLock, default, 0);
        public static ProfileStoreResult Saved(string writeLock) => Loaded(ProfileReadResult.Ok, default, writeLock);
        public static ProfileStoreResult Conflict() => new ProfileStoreResult(ProfileStoreOutcome.Conflict, default, default, null, default, 0);
        public static ProfileStoreResult Failed(CloudSaveFailure failure = CloudSaveFailure.Unknown)
            => new ProfileStoreResult(ProfileStoreOutcome.Error, default, default, null, failure, 0);
        public static ProfileStoreResult Retryable(CloudSaveFailure failure, float retryAfter = 0)
            => new ProfileStoreResult(ProfileStoreOutcome.RetryableError, default, default, null, failure, retryAfter);
    }
}
