using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Services.Multiplayer;

namespace AlienFarms.Networking.Session
{
    public static class SessionListingRules
    {
        public const int MaxRoomNameLength = 32;

        public static string SanitizeName(string name, string fallback)
        {
            string sanitized = CleanName(name);
            if (sanitized.Length == 0)
            {
                sanitized = CleanName(fallback);
            }

            return sanitized.Length == 0 ? "Alien Farms" : sanitized;
        }

        private static string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            var result = new StringBuilder(MaxRoomNameLength);
            name = name.Trim();
            for (int index = 0; index < name.Length;)
            {
                char character = name[index];
                int length = char.IsSurrogatePair(name, index) ? 2 : 1;
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(name, index);
                if (category != UnicodeCategory.Control && category != UnicodeCategory.Format &&
                    character != '<' && character != '>')
                {
                    if (result.Length + length > MaxRoomNameLength)
                    {
                        break;
                    }

                    result.Append(name, index, length);
                }

                index += length;
            }

            return result.ToString().Trim();
        }

        public static Dictionary<string, SessionProperty> BuildProperties(int protocol, string map, string mode, string host)
        {
            var properties = BuildMutableProperties(map, mode, SessionListingKeys.Open);
            properties.Add(SessionListingKeys.Protocol,
                new SessionProperty(ProtocolValue(protocol), VisibilityPropertyOptions.Public, PropertyIndex.String1));
            properties.Add(SessionListingKeys.Host, new SessionProperty(host ?? string.Empty));
            return properties;
        }

        public static Dictionary<string, SessionProperty> BuildMutableProperties(string map, string mode, string state) =>
            new Dictionary<string, SessionProperty>
            {
                { SessionListingKeys.Map, new SessionProperty(map ?? string.Empty, VisibilityPropertyOptions.Public, PropertyIndex.String2) },
                { SessionListingKeys.Mode, new SessionProperty(mode ?? string.Empty, VisibilityPropertyOptions.Public, PropertyIndex.String3) },
                { SessionListingKeys.State, new SessionProperty(state, VisibilityPropertyOptions.Public, PropertyIndex.String4) }
            };

        internal static string ProtocolValue(int protocol) => protocol.ToString(CultureInfo.InvariantCulture);
    }
}
