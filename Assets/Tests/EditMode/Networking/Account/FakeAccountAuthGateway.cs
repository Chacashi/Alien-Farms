using System.Collections.Generic;
using System.Threading.Tasks;
using AlienFarms.Networking.Account;

namespace AlienFarms.Networking.Tests.Account
{
    internal sealed class FakeAccountAuthGateway : IAccountAuthGateway
    {
        private bool _credentialsCleared;

        public List<string> Calls { get; } = new List<string>();
        public AuthCallResult LinkResult { get; set; }
        public AuthCallResult GoogleResult { get; set; }
        public AuthCallResult AnonymousResult { get; set; }
        public string GooglePlayerId { get; set; }
        public string PlayerId { get; private set; } = "original";
        public string LastToken { get; private set; }
        public bool IsSignedIn => PlayerId != null;

        public Task<AuthCallResult> LinkGoogleAsync(string idToken)
        {
            Calls.Add("link");
            LastToken = idToken;
            return Task.FromResult(LinkResult);
        }

        public Task<AuthCallResult> SignInGoogleAsync(string idToken)
        {
            Calls.Add("google");
            LastToken = idToken;
            if (GoogleResult.Ok)
            {
                PlayerId = GooglePlayerId;
            }

            return Task.FromResult(GoogleResult);
        }

        public Task<AuthCallResult> SignInAnonymouslyAsync()
        {
            Calls.Add("anonymous");
            if (AnonymousResult.Ok)
            {
                PlayerId = _credentialsCleared ? "new-guest" : "original";
            }

            return Task.FromResult(AnonymousResult);
        }

        public void SignOut(bool clearCredentials)
        {
            Calls.Add(clearCredentials ? "clear-sign-out" : "sign-out");
            _credentialsCleared = clearCredentials;
            PlayerId = null;
        }

        public Task<GoogleLinkQuery> QueryGoogleLinkAsync() => Task.FromResult(default(GoogleLinkQuery));

        public Task RefreshPlayerNameAsync()
        {
            Calls.Add("refresh");
            return Task.CompletedTask;
        }
    }
}
