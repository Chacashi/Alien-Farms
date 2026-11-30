using System;
using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ChatTimeRulesTests
    {
        [TestCase(0L, -300, 19, 0)]
        [TestCase(0L, 330, 5, 30)]
        [TestCase(-1L, 0, 23, 59)]
        [TestCase(86399L, 30, 0, 29)]
        public void ToLocalHourMinute_WrapsAcrossDayBoundaries(long unixSeconds, int offsetMinutes, int hour, int minute)
        {
            ChatTimeRules.ToLocalHourMinute(unixSeconds, TimeSpan.FromMinutes(offsetMinutes), out int h, out int m);
            Assert.That(h, Is.EqualTo(hour));
            Assert.That(m, Is.EqualTo(minute));
        }
    }
}
