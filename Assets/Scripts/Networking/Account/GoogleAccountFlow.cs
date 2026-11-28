using System;
using System.Threading.Tasks;
using AlienFarms.Core;

namespace AlienFarms.Networking.Account
{
    public sealed class GoogleAccountFlow
    {
        private readonly IAccountAuthGateway _gateway;

        public GoogleAccountFlow(IAccountAuthGateway gateway)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
        }

        public async Task<AccountChangeResult> LinkOrSwitchAsync(string idToken, Action<AccountStatus> onPhase)
        {
            onPhase?.Invoke(AccountStatus.Linking);
            AuthCallResult link = await _gateway.LinkGoogleAsync(idToken);
            if (link.Ok)
            {
                return Linked();
            }

            GoogleLinkError error = GoogleAccountRules.Classify(link.ErrorCode);
            if (error != GoogleLinkError.AlreadyLinkedElsewhere)
            {
                string errorKey = error == GoogleLinkError.Other ? link.ErrorKey : null;
                return new AccountChangeResult(AccountChangeOutcome.Failed,
                    errorKey ?? GoogleAccountRules.ToErrorKey(link.ErrorCode));
            }

            string previousPlayerId = _gateway.PlayerId;
            onPhase?.Invoke(AccountStatus.Switching);
            _gateway.SignOut(clearCredentials: false);
            AuthCallResult signIn = await _gateway.SignInGoogleAsync(idToken);
            if (signIn.Ok)
            {
                await _gateway.RefreshPlayerNameAsync();
                return string.Equals(previousPlayerId, _gateway.PlayerId, StringComparison.Ordinal)
                    ? Linked()
                    : new AccountChangeResult(AccountChangeOutcome.Switched, infoKey: AccountErrorKeys.Switched);
            }

            AuthCallResult restore = await _gateway.SignInAnonymouslyAsync();
            return restore.Ok
                ? new AccountChangeResult(AccountChangeOutcome.RestoredAfterFailure, AccountErrorKeys.SwitchFailed)
                : new AccountChangeResult(AccountChangeOutcome.Failed,
                    restore.ErrorKey ?? GoogleAccountRules.ToErrorKey(restore.ErrorCode));
        }

        public async Task<AccountChangeResult> SignOutToGuestAsync()
        {
            _gateway.SignOut(clearCredentials: true);
            AuthCallResult signIn = await _gateway.SignInAnonymouslyAsync();
            if (!signIn.Ok)
            {
                return new AccountChangeResult(AccountChangeOutcome.Failed, AccountErrorKeys.SignOutFailed);
            }

            await _gateway.RefreshPlayerNameAsync();
            return new AccountChangeResult(AccountChangeOutcome.SignedOutToGuest, infoKey: AccountErrorKeys.SignedOut);
        }

        private static AccountChangeResult Linked() =>
            new AccountChangeResult(AccountChangeOutcome.Linked, infoKey: AccountErrorKeys.Linked);
    }
}
