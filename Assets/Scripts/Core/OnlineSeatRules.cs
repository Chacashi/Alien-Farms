using System;

namespace AlienFarms.Core
{
    public static class OnlineSeatRules
    {
        public static PlayerId SeatOf(in OnlineParticipant participant) => participant.IsHost ? PlayerId.Player1 : PlayerId.Player2;

        public static bool TryFind(ReadOnlySpan<OnlineParticipant> participants, PlayerId seat, out OnlineParticipant participant)
        {
            foreach (OnlineParticipant candidate in participants)
            {
                if (SeatOf(candidate) == seat)
                {
                    participant = candidate;
                    return true;
                }
            }

            participant = default;
            return false;
        }
    }
}
