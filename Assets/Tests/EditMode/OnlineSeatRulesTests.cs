using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class OnlineSeatRulesTests
    {
        [Test]
        public void AssignsHostToPlayerOneRegardlessOfOrder()
        {
            var guest = new OnlineParticipant("guest", "Guest", false, true);
            var host = new OnlineParticipant("host", "Host", true, false);
            var participants = new[] { guest, host };

            Assert.That(OnlineSeatRules.TryFind(participants, PlayerId.Player1, out OnlineParticipant first), Is.True);
            Assert.That(first, Is.EqualTo(host));
            Assert.That(OnlineSeatRules.SeatOf(guest), Is.EqualTo(PlayerId.Player2));
            Assert.That(OnlineSeatRules.TryFind(new[] { host }, PlayerId.Player2, out _), Is.False);
        }
    }
}
