using AlienFarms.Core;
using AlienFarms.Networking.Session;
using NUnit.Framework;
using Unity.Collections;

namespace AlienFarms.Networking.Tests
{
    public sealed class KickRulesTests
    {
        [TestCase(true, OnlineLobbyPhase.Open, 1UL, true, true, true)]
        [TestCase(false, OnlineLobbyPhase.Open, 1UL, true, true, false)]
        [TestCase(true, OnlineLobbyPhase.Starting, 1UL, true, true, false)]
        [TestCase(true, OnlineLobbyPhase.Open, 0UL, true, true, false)]
        [TestCase(true, OnlineLobbyPhase.Open, 1UL, false, true, false)]
        [TestCase(true, OnlineLobbyPhase.Open, 1UL, true, false, false)]
        public void Evaluate_RequiresOpenHostRoomAndConnectedRemoteIdentity(bool isHost, OnlineLobbyPhase phase,
            ulong clientId, bool connected, bool hasUgsId, bool expected)
        {
            var target = new PlayerSlot
            {
                Id = PlayerId.Player2,
                ClientId = clientId,
                Connected = connected,
                UgsPlayerId = hasUgsId ? new FixedString64Bytes("guest") : default
            };

            Assert.That(KickRules.Evaluate(isHost, phase, 0, target), Is.EqualTo(expected));
        }

        [Test]
        public void Evaluate_EmptySeat_IsRejected()
        {
            Assert.That(KickRules.Evaluate(true, OnlineLobbyPhase.Open, 0, default), Is.False);
        }

        [TestCase(true, true, OnlineSessionErrorKeys.Kicked)]
        [TestCase(true, false, OnlineSessionErrorKeys.Kicked)]
        [TestCase(false, true, OnlineSessionErrorKeys.Kicked)]
        [TestCase(false, false, OnlineSessionErrorKeys.HostLeft)]
        public void RemovalKey_UsesNoticeOrHostPresence(bool kickNotice, bool hostStillPresent, string expected)
        {
            Assert.That(KickRules.RemovalKey(kickNotice, hostStillPresent), Is.EqualTo(expected));
        }
    }
}
