using System;
using AlienFarms.Core;

namespace AlienFarms.UI
{
    public static class LobbyBrowserRules
    {
        public const int PageSize = 6;

        public static int RefreshSeconds(double nextManualAt, double now) =>
            (int)Math.Ceiling(Math.Max(0d, nextManualAt - now));

        public static bool CanPage(int page, bool hasNext, bool loading, int direction) =>
            !loading && (direction == -1 && page > 0 || direction == 1 && hasNext);

        public static string RowStatusKey(in OnlineLobbyListing listing) =>
            listing.IsKickedHere ? LocalizationKeys.OnlineBrowseKicked : null;
    }
}
