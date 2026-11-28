using AlienFarms.Core;
using AlienFarms.Networking.Account;
using NUnit.Framework;
using Unity.Services.Authentication;
using Unity.Services.Core;

namespace AlienFarms.Networking.Tests.Account
{
    public sealed class GoogleAccountRulesTests
    {
        [Test]
        public void MapsAuthenticationErrors()
        {
            Assert.That(GoogleAccountRules.Classify(AuthenticationErrorCodes.AccountAlreadyLinked),
                Is.EqualTo(GoogleLinkError.AlreadyLinkedElsewhere));
            Assert.That(GoogleAccountRules.Classify(AuthenticationErrorCodes.AccountLinkLimitExceeded),
                Is.EqualTo(GoogleLinkError.OtherGoogleLinked));
            Assert.That(GoogleAccountRules.ToErrorKey(AuthenticationErrorCodes.AccountLinkLimitExceeded),
                Is.EqualTo(AccountErrorKeys.OtherGoogleLinked));
            Assert.That(GoogleAccountRules.ToErrorKey(AuthenticationErrorCodes.InvalidParameters),
                Is.EqualTo(AccountErrorKeys.TokenRejected));
            Assert.That(GoogleAccountRules.ToErrorKey(AuthenticationErrorCodes.InvalidProvider),
                Is.EqualTo(AccountErrorKeys.ProviderNotConfigured));
            Assert.That(GoogleAccountRules.ToErrorKey(CommonErrorCodes.TransportError),
                Is.EqualTo(OnlineSessionErrorKeys.NoConnection));
            Assert.That(GoogleAccountRules.ToErrorKey(-1), Is.EqualTo(AccountErrorKeys.GoogleFailed));
        }

        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Idle, false, true)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Idle, true, false)]
        [TestCase(OnlineSessionStatus.InSession, AccountStatus.Idle, false, false)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Checking, false, false)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.AwaitingBrowser, false, false)]
        public void OnlyIdleHubWithoutRejoinOfferAllowsAccountChange(OnlineSessionStatus session, AccountStatus account,
            bool hasRejoinOffer, bool expected)
        {
            Assert.That(GoogleAccountRules.CanChangeAccount(session, account, hasRejoinOffer), Is.EqualTo(expected));
        }
    }
}
