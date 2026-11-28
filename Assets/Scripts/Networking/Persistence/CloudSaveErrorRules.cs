using AlienFarms.Core;
using Unity.Services.CloudSave;

namespace AlienFarms.Networking.Persistence
{
    /// <summary>Cloud Save failure reason → localization key (<see cref="PlayerProgressErrorKeys"/>) and whether to retry.</summary>
    public static class CloudSaveErrorRules
    {
        public static string ToKey(CloudSaveExceptionReason reason) => Classify(reason) switch
        {
            CloudSaveFailure.Offline => PlayerProgressErrorKeys.Offline,
            CloudSaveFailure.RateLimited => PlayerProgressErrorKeys.RateLimited,
            CloudSaveFailure.Unavailable => PlayerProgressErrorKeys.Unavailable,
            CloudSaveFailure.SignedOut => PlayerProgressErrorKeys.SignedOut,
            _ => PlayerProgressErrorKeys.Unknown
        };

        public static CloudSaveFailure Classify(CloudSaveExceptionReason reason)
        {
            switch (reason)
            {
                case CloudSaveExceptionReason.NoInternetConnection:
                    return CloudSaveFailure.Offline;
                case CloudSaveExceptionReason.TooManyRequests:
                    return CloudSaveFailure.RateLimited;
                case CloudSaveExceptionReason.ServiceUnavailable:
                case CloudSaveExceptionReason.ProjectIdMissing:
                case CloudSaveExceptionReason.NotFound:
                    return CloudSaveFailure.Unavailable;
                case CloudSaveExceptionReason.PlayerIdMissing:
                case CloudSaveExceptionReason.AccessTokenMissing:
                case CloudSaveExceptionReason.Unauthorized:
                    return CloudSaveFailure.SignedOut;
                default:
                    return CloudSaveFailure.Unknown;
            }
        }

        /// <summary>Transient failures worth retrying with backoff: no connection, rate limit, service unavailable.</summary>
        public static bool IsRetryable(CloudSaveExceptionReason reason)
        {
            return reason == CloudSaveExceptionReason.NoInternetConnection
                || reason == CloudSaveExceptionReason.TooManyRequests
                || reason == CloudSaveExceptionReason.ServiceUnavailable;
        }
    }
}
