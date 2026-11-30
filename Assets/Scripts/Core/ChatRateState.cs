namespace AlienFarms.Core
{
    public struct ChatRateState
    {
        internal bool Initialized { get; set; }
        internal double Tokens { get; set; }
        internal double LastAccepted { get; set; }
    }
}
