namespace AlienFarms.Core
{
    public static class ProfileErrorKeys
    {
        public const string NicknameShort = "profile.error.nickname_short";
        public const string NicknameInvalid = "profile.error.nickname_invalid";
        public const string BirthdayInvalid = "profile.error.birthday_invalid";
        public const string BirthdayFuture = "profile.error.birthday_future";
        public const string AvatarUnknown = "profile.error.avatar_unknown";
        public const string Offline = "profile.error.offline";
        public const string RateLimited = "profile.error.rate_limited";
        public const string Unavailable = "profile.error.unavailable";
        public const string SignedOut = "profile.error.signed_out";
        public const string NewerSchema = "profile.error.newer_schema";
        public const string Busy = "profile.error.busy";
        public const string NotConfigured = "profile.error.not_configured";
        public const string Unknown = "profile.error.unknown";
        public const string Saved = "profile.info.saved";

        public static string For(CloudSaveFailure failure) => failure switch
        {
            CloudSaveFailure.Offline => Offline,
            CloudSaveFailure.RateLimited => RateLimited,
            CloudSaveFailure.Unavailable => Unavailable,
            CloudSaveFailure.SignedOut => SignedOut,
            _ => Unknown
        };
    }
}
