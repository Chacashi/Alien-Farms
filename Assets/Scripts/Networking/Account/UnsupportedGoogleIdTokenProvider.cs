using System.Threading;
using System.Threading.Tasks;
using AlienFarms.Core;

namespace AlienFarms.Networking.Account
{
    public sealed class UnsupportedGoogleIdTokenProvider : IGoogleIdTokenProvider
    {
        public bool IsSupported => false;

        public Task<GoogleIdTokenResult> RequestIdTokenAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GoogleIdTokenResult(GoogleIdTokenOutcome.Failed,
                errorKey: AccountErrorKeys.NotConfigured));

        public void Dispose()
        {
        }
    }
}
