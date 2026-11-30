using System;

namespace AlienFarms.Core
{
    public static class ChatTimeRules
    {
        public static void ToLocalHourMinute(long unixSeconds, TimeSpan offset, out int h, out int m)
        {
            const int secondsPerDay = 24 * 60 * 60;
            long ticks = (unixSeconds % secondsPerDay) * TimeSpan.TicksPerSecond
                + offset.Ticks % TimeSpan.TicksPerDay;
            ticks %= TimeSpan.TicksPerDay;
            if (ticks < 0)
            {
                ticks += TimeSpan.TicksPerDay;
            }

            h = (int)(ticks / TimeSpan.TicksPerHour);
            m = (int)(ticks / TimeSpan.TicksPerMinute % 60);
        }
    }
}
