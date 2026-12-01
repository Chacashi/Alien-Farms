using System;
using AlienFarms.Core;
using AlienFarms.Data;

namespace AlienFarms.Audio
{
    public static class OnlineLobbyCueRules
    {
        public static int Diff(in OnlineLobbySnapshot prev, in OnlineLobbySnapshot curr,
            bool includeRemotePicks, Span<UiSfxCue> output)
        {
            if (output.IsEmpty)
            {
                return 0;
            }

            if (prev.IsInRoom && curr.Phase == OnlineLobbyPhase.Starting && curr.HasLocalSeat)
            {
                output[0] = UiSfxCue.MatchStarting;
                return 1;
            }

            if (!prev.IsInRoom || !curr.IsInRoom)
            {
                return 0;
            }

            int count = 0;
            bool configChanged = prev.Config.Revision != 0 && curr.Config.Revision != 0
                && (prev.Config.MapIndex != curr.Config.MapIndex || prev.Config.ModeIndex != curr.Config.ModeIndex);
            if (configChanged)
            {
                output[count++] = UiSfxCue.RoomConfigChanged;
            }

            for (int i = (int)PlayerId.Player1; i <= (int)PlayerId.Player2 && count < output.Length; i++)
            {
                var id = (PlayerId)i;
                bool hadSeat = prev.TryGetSeat(id, out OnlineLobbySeat oldSeat);
                bool hasSeat = curr.TryGetSeat(id, out OnlineLobbySeat newSeat);
                if (!hadSeat && hasSeat && !newSeat.IsLocal)
                {
                    output[count++] = UiSfxCue.PlayerJoined;
                }
                else if (hadSeat && !hasSeat && !oldSeat.IsLocal)
                {
                    output[count++] = UiSfxCue.ConnectionLost;
                }
                else if (hadSeat && hasSeat)
                {
                    if ((newSeat.IsLocal || includeRemotePicks) && oldSeat.HasCharacter != newSeat.HasCharacter)
                    {
                        output[count++] = newSeat.HasCharacter ? UiSfxCue.CharacterConfirm : UiSfxCue.CharacterRelease;
                    }

                    if (count < output.Length && oldSeat.IsReady != newSeat.IsReady
                        && (newSeat.IsReady || !configChanged))
                    {
                        output[count++] = newSeat.IsReady ? UiSfxCue.ReadyOn : UiSfxCue.ReadyOff;
                    }
                }
            }

            return count;
        }
    }
}
