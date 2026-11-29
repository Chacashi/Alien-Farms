using AlienFarms.Networking.Session;
using NUnit.Framework;

namespace AlienFarms.Networking.Tests
{
    public sealed class LobbyQueryThrottleTests
    {
        [Test]
        public void ManualWaitsForCooldownAndAnIdleQuery()
        {
            var throttle = new LobbyQueryThrottle();
            Assert.That(throttle.TryBegin(10d, true), Is.True);
            Assert.That(throttle.NextManualAt, Is.EqualTo(12d));
            Assert.That(throttle.TryBegin(12d, true), Is.False);

            throttle.Complete(11d, false);
            Assert.That(throttle.TryBegin(11.9d, true), Is.False);
            Assert.That(throttle.TryBegin(12d, true), Is.True);
        }

        [Test]
        public void AutomaticRefreshRunsSixSecondsAfterTheLastStart()
        {
            var throttle = new LobbyQueryThrottle();
            Assert.That(throttle.TryBegin(0d, true), Is.True);
            throttle.Complete(1d, false);

            Assert.That(throttle.TryBegin(5.9d, false), Is.False);
            Assert.That(throttle.TryBegin(6d, false), Is.True);
        }

        [Test]
        public void RateLimitDoublesAndCapsDelayUntilAQuerySucceeds()
        {
            var throttle = new LobbyQueryThrottle();
            double now = 0d;
            foreach (double delay in new[] { 12d, 24d, 30d, 30d })
            {
                Assert.That(throttle.TryBegin(now, true), Is.True);
                throttle.Complete(now, true);
                Assert.That(throttle.NextManualAt, Is.EqualTo(now + delay));
                Assert.That(throttle.TryBegin(now + delay - 0.1d, false), Is.False);
                now += delay;
            }

            Assert.That(throttle.TryBegin(now, false), Is.True);
            throttle.Complete(now, false);
            Assert.That(throttle.TryBegin(now + 2d, true), Is.True);
            throttle.Complete(now + 2d, true);
            Assert.That(throttle.NextManualAt, Is.EqualTo(now + 14d));
        }
    }
}
