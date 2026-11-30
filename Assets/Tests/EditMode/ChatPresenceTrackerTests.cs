using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ChatPresenceTrackerTests
    {
        private readonly ChatPresenceChange[] _changes = new ChatPresenceChange[2];

        [Test]
        public void Prime_IsSilentAndUpdatesReportJoinAndLeaveBySeatId()
        {
            var tracker = new ChatPresenceTracker();
            OnlineLobbySeat host = Seat(PlayerId.Player1);
            OnlineLobbySeat guest = Seat(PlayerId.Player2);
            tracker.Prime(new[] { host }, 1);

            Assert.That(tracker.Update(new[] { host }, 1, _changes), Is.Zero);
            Assert.That(tracker.Update(new[] { guest, host }, 2, _changes), Is.EqualTo(1));
            AssertChange(ChatLineKind.Joined, guest);
            Assert.That(tracker.Update(new[] { host }, 1, _changes), Is.EqualTo(1));
            AssertChange(ChatLineKind.Left, guest);
        }

        [Test]
        public void Update_ReportsReadyOnlyOnRisingEdgeAndSuppressesItDuringConfigReset()
        {
            var tracker = new ChatPresenceTracker();
            var seats = new[] { Seat(PlayerId.Player2) };
            tracker.Prime(seats, 1);
            seats[0] = Seat(PlayerId.Player2, true);
            Assert.That(tracker.Update(seats, 1, _changes), Is.EqualTo(1));
            AssertChange(ChatLineKind.Ready, seats[0]);
            Assert.That(tracker.Update(seats, 1, _changes), Is.Zero);

            seats[0] = Seat(PlayerId.Player2);
            Assert.That(tracker.Update(seats, 1, _changes, readyReset: true), Is.Zero);
            seats[0] = Seat(PlayerId.Player2, true);
            Assert.That(tracker.Update(seats, 1, _changes, readyReset: true), Is.Zero);
            Assert.That(tracker.Update(seats, 1, _changes), Is.Zero);
        }

        [Test]
        public void MarkKicked_SuppressesOnlyNextLeaveOfThatSeat()
        {
            var tracker = new ChatPresenceTracker();
            var seats = new[] { Seat(PlayerId.Player1), Seat(PlayerId.Player2) };
            tracker.Prime(seats, 2);
            tracker.MarkKicked(PlayerId.Player2);
            Assert.That(tracker.Update(seats, 2, _changes), Is.Zero);
            Assert.That(tracker.Update(seats, 0, _changes), Is.EqualTo(1));
            AssertChange(ChatLineKind.Left, seats[0]);

            Assert.That(tracker.Update(seats, 2, _changes), Is.EqualTo(2));
            Assert.That(tracker.Update(seats, 1, _changes), Is.EqualTo(1));
            AssertChange(ChatLineKind.Left, seats[1]);
        }

        private void AssertChange(ChatLineKind kind, OnlineLobbySeat seat)
        {
            Assert.That(_changes[0].Kind, Is.EqualTo(kind));
            Assert.That(_changes[0].Seat, Is.EqualTo(seat));
        }

        private static OnlineLobbySeat Seat(PlayerId id, bool ready = false)
            => new OnlineLobbySeat(id, 0, id.ToString(), false, id == PlayerId.Player1, ready);
    }
}
