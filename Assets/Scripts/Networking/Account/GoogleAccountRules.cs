using AlienFarms.Core;
using AlienFarms.Networking.Session;
using Unity.Services.Authentication;
using Unity.Services.Core;

namespace AlienFarms.Networking.Account
{
    public static class GoogleAccountRules
    {
        public static GoogleLinkError Classify(int errorCode)
        {
            if (errorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
            {
                return GoogleLinkError.AlreadyLinkedElsewhere;
            }

            if (errorCode == AuthenticationErrorCodes.AccountLinkLimitExceeded)
            {
                return GoogleLinkError.OtherGoogleLinked;
            }

            if (errorCode == AuthenticationErrorCodes.InvalidParameters)
            {
                return GoogleLinkError.TokenRejected;
            }

            if (errorCode == AuthenticationErrorCodes.InvalidProvider)
            {
                return GoogleLinkError.ProviderNotConfigured;
            }

            return GoogleLinkError.Other;
        }

        public static string ToErrorKey(int errorCode) => errorCode == CommonErrorCodes.NotFound
            ? AccountErrorKeys.GoogleFailed
            : Classify(errorCode) switch
            {
                GoogleLinkError.OtherGoogleLinked => AccountErrorKeys.OtherGoogleLinked,
                GoogleLinkError.TokenRejected => AccountErrorKeys.TokenRejected,
                GoogleLinkError.ProviderNotConfigured => AccountErrorKeys.ProviderNotConfigured,
                _ => OnlineSessionErrorMapper.FromRequestErrorCode(errorCode, AccountErrorKeys.GoogleFailed)
            };

        public static bool CanChangeAccount(OnlineSessionStatus sessionStatus, AccountStatus accountStatus, bool hasRejoinOffer) =>
            sessionStatus == OnlineSessionStatus.Ready && accountStatus == AccountStatus.Idle && !hasRejoinOffer;
    }
}
