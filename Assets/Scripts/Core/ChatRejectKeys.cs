namespace AlienFarms.Core
{
    public static class ChatRejectKeys
    {
        public const string TooFast = "chat.error.too_fast";
        public const string Unavailable = "chat.error.unavailable";

        public static string ToKey(ChatRejectReason reason) => reason switch
        {
            ChatRejectReason.None or ChatRejectReason.Empty => null,
            ChatRejectReason.TooFast => TooFast,
            _ => Unavailable
        };
    }
}
