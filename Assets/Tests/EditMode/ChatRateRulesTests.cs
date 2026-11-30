using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ChatRateRulesTests
    {
        [Test]
        public void TryConsume_AllowsBurstThenRefillsOneTokenPerInterval()
        {
            var limits = new ChatRateLimits(3, 1.5, 0);
            var state = new ChatRateState();
            for (int i = 0; i < 3; i++)
            {
                Assert.That(ChatRateRules.TryConsume(ref state, 0, limits), Is.True);
            }

            Assert.That(ChatRateRules.TryConsume(ref state, 0, limits), Is.False);
            Assert.That(ChatRateRules.TryConsume(ref state, 1.49, limits), Is.False);
            Assert.That(ChatRateRules.TryConsume(ref state, 1.5, limits), Is.True);
            Assert.That(ChatRateRules.TryConsume(ref state, 1.5, limits), Is.False);
        }

        [Test]
        public void TryConsume_EnforcesMinIntervalUntilReset()
        {
            var limits = new ChatRateLimits(3, 1.5, 0.4);
            var state = new ChatRateState();

            Assert.That(ChatRateRules.TryConsume(ref state, 0, limits), Is.True);
            Assert.That(ChatRateRules.TryConsume(ref state, 0.39, limits), Is.False);
            Assert.That(ChatRateRules.TryConsume(ref state, 0.4, limits), Is.True);
            Assert.That(ChatRateRules.TryConsume(ref state, 0.4, limits), Is.False);
            ChatRateRules.Reset(ref state);
            Assert.That(ChatRateRules.TryConsume(ref state, 0.4, limits), Is.True);
        }
    }
}
