using System.Threading.Tasks;

namespace AlienFarms.Networking.Profile
{
    public interface IPlayerNameGateway
    {
        string PlayerName { get; }
        Task<string> UpdatePlayerNameAsync(string name);
    }
}
