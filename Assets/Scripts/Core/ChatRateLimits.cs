namespace AlienFarms.Core
{
    public readonly struct ChatRateLimits
    {
        public ChatRateLimits(int burst, double refillSeconds, double minIntervalSeconds)
        {
            Burst = burst;
            RefillSeconds = refillSeconds;
            MinIntervalSeconds = minIntervalSeconds;
        }

        public int Burst { get; }
        public double RefillSeconds { get; }
        public double MinIntervalSeconds { get; }
    }
}
