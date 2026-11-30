namespace AlienFarms.Core
{
    public readonly struct ChatLine
    {
        public ChatLine(uint sequence, ChatLineKind kind, PlayerId seat, int arg,
            string senderName, string senderUgsId, string text, long unixSeconds, bool isLocal)
        {
            Sequence = sequence;
            Kind = kind;
            Seat = seat;
            Arg = arg;
            SenderName = senderName;
            SenderUgsId = senderUgsId;
            Text = text;
            UnixSeconds = unixSeconds;
            IsLocal = isLocal;
        }

        public uint Sequence { get; }
        public ChatLineKind Kind { get; }
        public PlayerId Seat { get; }
        public int Arg { get; }
        public string SenderName { get; }
        public string SenderUgsId { get; }
        public string Text { get; }
        public long UnixSeconds { get; }
        public bool IsLocal { get; }
        public bool IsSystem => Kind >= ChatLineKind.Joined;
    }
}
