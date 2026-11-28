using System.Threading.Tasks;

namespace AlienFarms.Networking.Account
{
    public interface IAccountAuthGateway
    {
        bool IsSignedIn { get; }
        string PlayerId { get; }

        Task<AuthCallResult> LinkGoogleAsync(string idToken);
        Task<AuthCallResult> SignInGoogleAsync(string idToken);
        Task<AuthCallResult> SignInAnonymouslyAsync();
        void SignOut(bool clearCredentials);
        Task<GoogleLinkQuery> QueryGoogleLinkAsync();
        Task RefreshPlayerNameAsync();
    }
}
