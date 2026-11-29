using System;
using System.Collections.Generic;
using AlienFarms.Core;
using AlienFarms.Data;
using Unity.Services.Multiplayer;

namespace AlienFarms.Networking.Session
{
    public static class LobbyListingRules
    {
        public static List<FilterOption> BuildFilters(int protocol, string map, string mode)
        {
            var filters = new List<FilterOption>(5)
            {
                new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater),
                new FilterOption(FilterField.StringIndex1, SessionListingRules.ProtocolValue(protocol), FilterOperation.Equal),
                new FilterOption(FilterField.StringIndex4, SessionListingKeys.Open, FilterOperation.Equal)
            };

            if (!string.IsNullOrEmpty(map))
            {
                filters.Add(new FilterOption(FilterField.StringIndex2, map, FilterOperation.Equal));
            }

            if (!string.IsNullOrEmpty(mode))
            {
                filters.Add(new FilterOption(FilterField.StringIndex3, mode, FilterOperation.Equal));
            }

            return filters;
        }

        public static bool TryCreateListing(ISessionInfo session, int protocol, LobbyConfigCatalog catalog,
            bool isKickedHere, out OnlineLobbyListing listing)
        {
            listing = default;
            if (session == null || string.IsNullOrEmpty(session.Id) ||
                ReadProperty(session.Properties, SessionListingKeys.Protocol) != SessionListingRules.ProtocolValue(protocol) ||
                ReadProperty(session.Properties, SessionListingKeys.State) != SessionListingKeys.Open)
            {
                return false;
            }

            int map = catalog != null ? catalog.IndexOfMap(ReadProperty(session.Properties, SessionListingKeys.Map)) : -1;
            int mode = catalog != null ? catalog.IndexOfMode(ReadProperty(session.Properties, SessionListingKeys.Mode)) : -1;
            int players = session.MaxPlayers - Math.Max(0, Math.Min(session.AvailableSlots, session.MaxPlayers));
            string name = SessionListingRules.SanitizeName(session.Name, "?");
            string host = SessionListingRules.SanitizeName(ReadProperty(session.Properties, SessionListingKeys.Host), "?");
            listing = new OnlineLobbyListing(session.Id, name, host, map, mode, players, session.MaxPlayers, isKickedHere);
            return true;
        }

        internal static string ReadProperty(IReadOnlyDictionary<string, SessionProperty> properties, string key) =>
            properties != null && properties.TryGetValue(key, out SessionProperty property) ? property?.Value : null;
    }
}
