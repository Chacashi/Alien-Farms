using System.Threading.Tasks;

namespace AlienFarms.Networking.Profile
{
    public interface IPlayerProfileStore
    {
        Task<ProfileStoreResult> LoadOwnAsync();
        Task<ProfileStoreResult> SaveOwnAsync(PlayerProfileRecord record, string writeLock);
    }
}
