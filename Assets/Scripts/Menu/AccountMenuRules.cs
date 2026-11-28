using AlienFarms.Core;

namespace AlienFarms.Menu
{
    public static class AccountMenuRules
    {
        public static (AccountButtonMode Mode, bool Interactable) Resolve(
            OnlineSessionStatus sessionStatus, AccountStatus accountStatus, AccountProvider provider, bool available)
        {
            if (!available)
            {
                return (AccountButtonMode.Hidden, false);
            }

            bool ready = sessionStatus == OnlineSessionStatus.Ready;
            return accountStatus switch
            {
                AccountStatus.Checking => (AccountButtonMode.Checking, false),
                AccountStatus.AwaitingBrowser => (AccountButtonMode.Cancel, true),
                AccountStatus.Linking or AccountStatus.Switching or AccountStatus.SigningOut => (AccountButtonMode.Working, false),
                _ => (provider == AccountProvider.Google ? AccountButtonMode.SignOut : AccountButtonMode.SignInGoogle, ready)
            };
        }
    }
}
