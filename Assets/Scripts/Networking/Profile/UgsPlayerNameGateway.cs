using System.Threading.Tasks;
using AlienFarms.Networking.Session;

namespace AlienFarms.Networking.Profile
{
    public sealed class UgsPlayerNameGateway : IPlayerNameGateway
    {
        private readonly UgsBootstrapper _bootstrapper;

        public UgsPlayerNameGateway(UgsBootstrapper bootstrapper) => _bootstrapper = bootstrapper;

        public string PlayerName => _bootstrapper.PlayerName;
        public Task<string> UpdatePlayerNameAsync(string name) => _bootstrapper.UpdatePlayerNameAsync(name);
    }
}
