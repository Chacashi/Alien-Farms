using AlienFarms.Core;
using AlienFarms.Menu;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class AccountMenuRulesTests
    {
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.AwaitingBrowser, AccountProvider.Google, false, AccountButtonMode.Hidden, false)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Checking, AccountProvider.Unknown, true, AccountButtonMode.Checking, false)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.AwaitingBrowser, AccountProvider.Anonymous, true, AccountButtonMode.Cancel, true)]
        [TestCase(OnlineSessionStatus.SigningIn, AccountStatus.AwaitingBrowser, AccountProvider.Unknown, true, AccountButtonMode.Cancel, true)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Linking, AccountProvider.Anonymous, true, AccountButtonMode.Working, false)]
        [TestCase(OnlineSessionStatus.SigningIn, AccountStatus.Switching, AccountProvider.Unknown, true, AccountButtonMode.Working, false)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.SigningOut, AccountProvider.Google, true, AccountButtonMode.Working, false)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Idle, AccountProvider.Google, true, AccountButtonMode.SignOut, true)]
        [TestCase(OnlineSessionStatus.InSession, AccountStatus.Idle, AccountProvider.Google, true, AccountButtonMode.SignOut, false)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Idle, AccountProvider.Anonymous, true, AccountButtonMode.SignInGoogle, true)]
        [TestCase(OnlineSessionStatus.Ready, AccountStatus.Idle, AccountProvider.Unknown, true, AccountButtonMode.SignInGoogle, true)]
        [TestCase(OnlineSessionStatus.SignedOut, AccountStatus.Idle, AccountProvider.Unknown, true, AccountButtonMode.SignInGoogle, false)]
        public void Resolve_ReturnsExpectedModeAndInteractability(OnlineSessionStatus sessionStatus, AccountStatus accountStatus,
            AccountProvider provider, bool available, AccountButtonMode expectedMode, bool expectedInteractable)
        {
            var (mode, interactable) = AccountMenuRules.Resolve(sessionStatus, accountStatus, provider, available);

            Assert.That(mode, Is.EqualTo(expectedMode));
            Assert.That(interactable, Is.EqualTo(expectedInteractable));
        }
    }
}
