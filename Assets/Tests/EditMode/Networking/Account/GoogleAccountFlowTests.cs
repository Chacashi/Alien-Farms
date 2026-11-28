using System.Collections.Generic;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Networking.Account;
using NUnit.Framework;
using Unity.Services.Authentication;

namespace AlienFarms.Networking.Tests.Account
{
    public sealed class GoogleAccountFlowTests
    {
        private const string TestToken = "test-token";
        private static readonly AuthCallResult Success = new AuthCallResult(true);
        private static readonly AuthCallResult AlreadyLinked = new AuthCallResult(false,
            AuthenticationErrorCodes.AccountAlreadyLinked);

        [Test]
        public async Task LinkKeepsPlayerAndPublishesLinked()
        {
            var gateway = new FakeAccountAuthGateway { LinkResult = Success };
            var phases = new List<AccountStatus>();
            var flow = new GoogleAccountFlow(gateway);

            AccountChangeResult result = await flow.LinkOrSwitchAsync(TestToken, phases.Add);

            Assert.That(result.Outcome, Is.EqualTo(AccountChangeOutcome.Linked));
            Assert.That(result.InfoKey, Is.EqualTo(AccountErrorKeys.Linked));
            Assert.That(result.ErrorKey, Is.Null);
            Assert.That(phases, Is.EqualTo(new[] { AccountStatus.Linking }));
            Assert.That(gateway.PlayerId, Is.EqualTo("original"));
            Assert.That(gateway.Calls, Is.EqualTo(new[] { "link" }));
            Assert.That(gateway.LastToken, Is.EqualTo(TestToken));
        }

        [TestCase("existing", AccountChangeOutcome.Switched, AccountErrorKeys.Switched)]
        [TestCase("original", AccountChangeOutcome.Linked, AccountErrorKeys.Linked)]
        public async Task AlreadyLinkedSignsIntoGoogleAndRefreshesName(string playerId, AccountChangeOutcome expected,
            string infoKey)
        {
            var gateway = new FakeAccountAuthGateway { LinkResult = AlreadyLinked, GoogleResult = Success, GooglePlayerId = playerId };
            var phases = new List<AccountStatus>();
            var flow = new GoogleAccountFlow(gateway);

            AccountChangeResult result = await flow.LinkOrSwitchAsync(TestToken, phases.Add);

            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.InfoKey, Is.EqualTo(infoKey));
            Assert.That(phases, Is.EqualTo(new[] { AccountStatus.Linking, AccountStatus.Switching }));
            Assert.That(gateway.PlayerId, Is.EqualTo(playerId));
            Assert.That(gateway.Calls, Is.EqualTo(new[] { "link", "sign-out", "google", "refresh" }));
            Assert.That(gateway.LastToken, Is.EqualTo(TestToken));
        }

        [TestCase(true, AccountChangeOutcome.RestoredAfterFailure, AccountErrorKeys.SwitchFailed)]
        [TestCase(false, AccountChangeOutcome.Failed, OnlineSessionErrorKeys.NoConnection)]
        public async Task FailedSwitchAttemptsToRestoreOriginalPlayer(bool restoreOk, AccountChangeOutcome expected,
            string errorKey)
        {
            var gateway = new FakeAccountAuthGateway
            {
                LinkResult = AlreadyLinked,
                AnonymousResult = new AuthCallResult(restoreOk, errorKey: OnlineSessionErrorKeys.NoConnection)
            };
            var flow = new GoogleAccountFlow(gateway);

            AccountChangeResult result = await flow.LinkOrSwitchAsync(TestToken, null);

            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.ErrorKey, Is.EqualTo(errorKey));
            Assert.That(result.InfoKey, Is.Null);
            Assert.That(gateway.Calls, Is.EqualTo(new[] { "link", "sign-out", "google", "anonymous" }));
            Assert.That(gateway.PlayerId, Is.EqualTo(restoreOk ? "original" : null));
        }

        [Test]
        public async Task LinkLimitDoesNotSignOutCurrentPlayer()
        {
            var gateway = new FakeAccountAuthGateway
            {
                LinkResult = new AuthCallResult(false, AuthenticationErrorCodes.AccountLinkLimitExceeded)
            };
            var flow = new GoogleAccountFlow(gateway);

            AccountChangeResult result = await flow.LinkOrSwitchAsync(TestToken, null);

            Assert.That(result.Outcome, Is.EqualTo(AccountChangeOutcome.Failed));
            Assert.That(result.ErrorKey, Is.EqualTo(AccountErrorKeys.OtherGoogleLinked));
            Assert.That(gateway.PlayerId, Is.EqualTo("original"));
            Assert.That(gateway.Calls, Is.EqualTo(new[] { "link" }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SignOutClearsCredentialsBeforeCreatingGuest(bool guestSignInSucceeds)
        {
            var gateway = new FakeAccountAuthGateway { AnonymousResult = new AuthCallResult(guestSignInSucceeds) };
            var flow = new GoogleAccountFlow(gateway);

            AccountChangeResult result = await flow.SignOutToGuestAsync();

            if (guestSignInSucceeds)
            {
                Assert.That(result.Outcome, Is.EqualTo(AccountChangeOutcome.SignedOutToGuest));
                Assert.That(result.InfoKey, Is.EqualTo(AccountErrorKeys.SignedOut));
                Assert.That(gateway.PlayerId, Is.EqualTo("new-guest"));
                Assert.That(gateway.Calls, Is.EqualTo(new[] { "clear-sign-out", "anonymous", "refresh" }));
            }
            else
            {
                Assert.That(result.Outcome, Is.EqualTo(AccountChangeOutcome.Failed));
                Assert.That(result.ErrorKey, Is.EqualTo(AccountErrorKeys.SignOutFailed));
                Assert.That(gateway.IsSignedIn, Is.False);
                Assert.That(gateway.Calls, Is.EqualTo(new[] { "clear-sign-out", "anonymous" }));
            }
        }
    }
}
