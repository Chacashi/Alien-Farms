using AlienFarms.Networking.Session;
using NUnit.Framework;

namespace AlienFarms.Networking.Tests
{
    public sealed class SessionListingBackoffTests
    {
        [Test]
        public void FailuresDoubleTheDelayUpToThirtySeconds()
        {
            var backoff = new SessionListingBackoff();
            Assert.That(backoff.HasFailed, Is.False);

            foreach (double delay in new[] { 1d, 2d, 4d, 8d, 16d, 30d, 30d })
            {
                Assert.That(backoff.RecordFailure(), Is.EqualTo(delay));
                Assert.That(backoff.HasFailed, Is.True);
            }
        }

        [Test]
        public void ResetRestartsTheFailureStreakAtOneSecond()
        {
            var backoff = new SessionListingBackoff();
            backoff.RecordFailure();
            backoff.RecordFailure();
            backoff.Reset();

            Assert.That(backoff.HasFailed, Is.False);
            Assert.That(backoff.RecordFailure(), Is.EqualTo(1d));
        }
    }
}
