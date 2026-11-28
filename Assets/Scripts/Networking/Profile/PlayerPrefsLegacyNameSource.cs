using AlienFarms.Data;
using UnityEngine;

namespace AlienFarms.Networking.Profile
{
    public sealed class PlayerPrefsLegacyNameSource : ILegacyNameSource
    {
#pragma warning disable CS0618 // This adapter owns the one-time migration.
        private const string Key = OnlineSessionChannel.DisplayNamePrefsKey;
#pragma warning restore CS0618

        public string Read() => PlayerPrefs.GetString(Key, string.Empty);

        public void Clear()
        {
            if (PlayerPrefs.HasKey(Key))
            {
                PlayerPrefs.DeleteKey(Key);
                PlayerPrefs.Save();
            }
        }
    }
}
