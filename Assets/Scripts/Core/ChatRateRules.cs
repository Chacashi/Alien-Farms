using System;

namespace AlienFarms.Core
{
    public static class ChatRateRules
    {
        public static bool TryConsume(ref ChatRateState state, double now, in ChatRateLimits limits)
        {
            if (limits.Burst < 1 || !(limits.RefillSeconds > 0) || !(limits.MinIntervalSeconds >= 0)
                || double.IsNaN(now) || double.IsInfinity(now))
            {
                return false;
            }

            double tokens = limits.Burst;
            if (state.Initialized)
            {
                if (now < state.LastAccepted + limits.MinIntervalSeconds)
                {
                    return false;
                }

                tokens = Math.Min(limits.Burst, state.Tokens + (now - state.LastAccepted) / limits.RefillSeconds);
            }

            if (tokens < 1)
            {
                return false;
            }

            state.Initialized = true;
            state.Tokens = tokens - 1;
            state.LastAccepted = now;
            return true;
        }

        public static void Reset(ref ChatRateState state) => state = default;
    }
}
