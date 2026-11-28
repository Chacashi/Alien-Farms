using AlienFarms.Core;

namespace AlienFarms.Networking.Profile
{
    public readonly struct PlayerProfileRecord
    {
        public PlayerProfileRecord(int version, PlayerProfileData profile, long updatedAt)
        {
            Version = version;
            Profile = profile;
            UpdatedAt = updatedAt;
        }

        public int Version { get; }
        public PlayerProfileData Profile { get; }
        public long UpdatedAt { get; }
    }
}
