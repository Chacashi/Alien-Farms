namespace AlienFarms.Core
{
    public static class LobbyChatRules
    {
        public static ChatRejectReason Evaluate(bool isOpen, bool seated, bool banned, ChatLineKind kind,
            int phraseId, int phraseCount, bool cleanEmpty, bool rateOk)
        {
            if (!isOpen)
            {
                return ChatRejectReason.Closed;
            }

            if (!seated)
            {
                return ChatRejectReason.NotSeated;
            }

            if (banned)
            {
                return ChatRejectReason.Banned;
            }

            if (kind == ChatLineKind.Phrase)
            {
                if (phraseId < 0 || phraseId >= phraseCount)
                {
                    return ChatRejectReason.InvalidPhrase;
                }
            }
            else if (kind != ChatLineKind.Text || cleanEmpty)
            {
                return ChatRejectReason.Empty;
            }

            return rateOk ? ChatRejectReason.None : ChatRejectReason.TooFast;
        }
    }
}
