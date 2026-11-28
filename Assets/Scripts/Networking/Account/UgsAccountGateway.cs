using System;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Networking.Session;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace AlienFarms.Networking.Account
{
    public sealed class UgsAccountGateway : IAccountAuthGateway
    {
        private readonly UgsBootstrapper _bootstrapper;

        public UgsAccountGateway(UgsBootstrapper bootstrapper)
        {
            _bootstrapper = bootstrapper ?? throw new ArgumentNullException(nameof(bootstrapper));
        }

        public bool IsSignedIn => _bootstrapper.IsSignedIn;
        public string PlayerId => _bootstrapper.PlayerId;

        public Task<AuthCallResult> LinkGoogleAsync(string idToken) =>
            CallAsync(auth => auth.LinkWithGoogleAsync(idToken));

        public Task<AuthCallResult> SignInGoogleAsync(string idToken) =>
            CallAsync(auth => auth.SignInWithGoogleAsync(idToken));

        public Task<AuthCallResult> SignInAnonymouslyAsync() => CallAsync(_bootstrapper.SignInAnonymouslyAsync);

        public void SignOut(bool clearCredentials) => _bootstrapper.Authentication?.SignOut(clearCredentials);

        public Task RefreshPlayerNameAsync() => _bootstrapper.RefreshPlayerNameAsync();

        public async Task<GoogleLinkQuery> QueryGoogleLinkAsync()
        {
            try
            {
                IAuthenticationService auth = _bootstrapper.Authentication;
                if (auth == null || !auth.IsSignedIn)
                {
                    return default;
                }

                string playerId = auth.PlayerId;
                PlayerInfo info = auth.PlayerInfo;
                if (info == null || info.Id != playerId)
                {
                    info = await auth.GetPlayerInfoAsync();
                }

                return auth.IsSignedIn && auth.PlayerId == playerId && info != null && info.Id == playerId
                    ? new GoogleLinkQuery(true, !string.IsNullOrEmpty(info.GetGoogleId()))
                    : default;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[{nameof(UgsAccountGateway)}] Google link query failed: {exception.GetType().Name}");
                return default;
            }
        }

        private async Task<AuthCallResult> CallAsync(Func<IAuthenticationService, Task> call)
        {
            IAuthenticationService auth = _bootstrapper.Authentication;
            if (auth == null)
            {
                return new AuthCallResult(false, errorKey: OnlineSessionErrorKeys.ServicesUnavailable);
            }

            try
            {
                await call(auth);
                return new AuthCallResult(true);
            }
            catch (RequestFailedException exception)
            {
                return new AuthCallResult(false, exception.ErrorCode, GoogleAccountRules.ToErrorKey(exception.ErrorCode));
            }
        }
    }
}
