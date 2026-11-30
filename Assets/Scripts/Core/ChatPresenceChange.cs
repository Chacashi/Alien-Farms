namespace AlienFarms.Core
{
    public readonly struct ChatPresenceChange
    {
        public ChatPresenceChange(ChatLineKind kind, in OnlineLobbySeat seat)
        {
            Kind = kind;
            Seat = seat;
        }

        public ChatLineKind Kind { get; }
        public OnlineLobbySeat Seat { get; }
    }
}
