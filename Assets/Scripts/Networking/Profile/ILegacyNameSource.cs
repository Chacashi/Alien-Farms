namespace AlienFarms.Networking.Profile
{
    public interface ILegacyNameSource
    {
        string Read();
        void Clear();
    }
}
