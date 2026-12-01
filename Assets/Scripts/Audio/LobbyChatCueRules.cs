using AlienFarms.Core;
using AlienFarms.Data;

namespace AlienFarms.Audio
{
    public static class LobbyChatCueRules
    {
        public static UiSfxCue ForLine(in ChatLine line)
        {
            if (line.IsSystem)
            {
                return UiSfxCue.ChatNotice;
            }

            return line.IsLocal ? UiSfxCue.ChatSent : UiSfxCue.ChatMessage;
        }
    }
}
