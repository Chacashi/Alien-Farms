using AlienFarms.Core;

namespace AlienFarms.Networking.Session
{
    public static class KickRules
    {
        public static bool Evaluate(bool isHost, OnlineLobbyPhase phase, ulong localClientId, in PlayerSlot target)
        {
            return isHost && phase == OnlineLobbyPhase.Open && target.IsOccupied && target.Connected
                && target.ClientId != localClientId && target.UgsPlayerId.Length > 0;
        }

        public static string RemovalKey(bool kickNotice, bool hostStillPresent)
        {
            return kickNotice || hostStillPresent ? OnlineSessionErrorKeys.Kicked : OnlineSessionErrorKeys.HostLeft;
        }
    }
}
