using System;
using System.Threading;
using System.Threading.Tasks;

namespace AlienFarms.Networking.Account
{
    public interface IGoogleIdTokenProvider : IDisposable
    {
        bool IsSupported { get; }
        Task<GoogleIdTokenResult> RequestIdTokenAsync(CancellationToken cancellationToken);
    }
}
