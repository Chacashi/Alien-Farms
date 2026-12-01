using AlienFarms.Core;
using AlienFarms.Data;

namespace AlienFarms.Audio
{
    public static class OnlineSessionCueRules
    {
        public static UiSfxCue OnStatusChanged(OnlineSessionStatus prev, OnlineSessionStatus curr,
            bool hasError, bool joiningIsRejoin, bool roomWasOpen, bool wasKicked = false, bool fromBrowser = false)
        {
            if (prev == OnlineSessionStatus.Ready && curr == OnlineSessionStatus.Creating)
            {
                return UiSfxCue.CreateRoom;
            }

            if (prev == OnlineSessionStatus.Ready && curr == OnlineSessionStatus.Joining && !joiningIsRejoin)
            {
                return fromBrowser ? UiSfxCue.BrowserJoin : UiSfxCue.JoinRoom;
            }

            if (curr == OnlineSessionStatus.InSession
                && (prev == OnlineSessionStatus.Creating || prev == OnlineSessionStatus.Joining))
            {
                return prev == OnlineSessionStatus.Joining && joiningIsRejoin
                    ? UiSfxCue.PlayerReconnected
                    : UiSfxCue.ConnectionSucceeded;
            }

            if (prev == OnlineSessionStatus.InSession && curr == OnlineSessionStatus.Leaving)
            {
                return wasKicked ? UiSfxCue.Kicked
                    : hasError && roomWasOpen ? UiSfxCue.ConnectionLost : UiSfxCue.None;
            }

            return UiSfxCue.None;
        }

        public static bool IsArrivalNotice(OnlineSessionStatus status, string errorKey)
        {
            return status != OnlineSessionStatus.InSession
                && (errorKey == OnlineSessionErrorKeys.HostLeft || errorKey == OnlineSessionErrorKeys.ConnectionLost);
        }
    }
}
