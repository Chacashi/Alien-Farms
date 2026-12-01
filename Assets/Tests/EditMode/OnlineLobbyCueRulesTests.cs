using AlienFarms.Audio;
using AlienFarms.Core;
using AlienFarms.Data;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class OnlineLobbyCueRulesTests
    {
        private const int NoPick = OnlineLobbySeat.NoCharacter;

        [Test]
        public void Diff_FirstPublication_IsSilent()
        {
            var output = new UiSfxCue[4];
            Assert.That(OnlineLobbyCueRules.Diff(default, Room(0, 1), true, output), Is.Zero);
        }

        [TestCase(true, NoPick, 1, UiSfxCue.CharacterConfirm)]
        [TestCase(true, 1, NoPick, UiSfxCue.CharacterRelease)]
        [TestCase(false, NoPick, 1, UiSfxCue.CharacterConfirm)]
        [TestCase(false, 1, NoPick, UiSfxCue.CharacterRelease)]
        public void Diff_PickChanges_EmitCue(bool local, int oldPick, int newPick, UiSfxCue expected)
        {
            OnlineLobbySnapshot previous = local ? Room(oldPick, NoPick) : Room(NoPick, oldPick);
            OnlineLobbySnapshot current = local ? Room(newPick, NoPick) : Room(NoPick, newPick);
            var output = new UiSfxCue[4];

            Assert.That(OnlineLobbyCueRules.Diff(previous, current, true, output), Is.EqualTo(1));
            Assert.That(output[0], Is.EqualTo(expected));
        }

        [TestCase(NoPick, 1)]
        [TestCase(1, NoPick)]
        public void Diff_RemotePicksDisabled_OnlyEmitsLocalCue(int oldRemotePick, int newRemotePick)
        {
            var output = new UiSfxCue[4];

            int count = OnlineLobbyCueRules.Diff(Room(NoPick, oldRemotePick), Room(0, newRemotePick), false, output);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(output[0], Is.EqualTo(UiSfxCue.CharacterConfirm));
        }

        [Test]
        public void Diff_OpenToStarting_OnlyEmitsMatchStarting()
        {
            var output = new UiSfxCue[4];
            Assert.That(OnlineLobbyCueRules.Diff(Room(NoPick, NoPick),
                Room(0, 1, OnlineLobbyPhase.Starting), true, output), Is.EqualTo(1));
            Assert.That(output[0], Is.EqualTo(UiSfxCue.MatchStarting));
        }

        [TestCase(true, true, UiSfxCue.ReadyOn)]
        [TestCase(true, false, UiSfxCue.ReadyOff)]
        [TestCase(false, true, UiSfxCue.ReadyOn)]
        [TestCase(false, false, UiSfxCue.ReadyOff)]
        public void Diff_ReadyChanges_EmitCueForEitherSeat(bool local, bool ready, UiSfxCue expected)
        {
            OnlineLobbySnapshot previous = Room(0, 1, localReady: local && !ready, remoteReady: !local && !ready);
            OnlineLobbySnapshot current = Room(0, 1, localReady: local && ready, remoteReady: !local && ready);
            var output = new UiSfxCue[1];

            Assert.That(OnlineLobbyCueRules.Diff(previous, current, false, output), Is.EqualTo(1));
            Assert.That(output[0], Is.EqualTo(expected));
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        public void Diff_ConfigChange_EmitsOneCueAndSuppressesReadyOff(int map, int mode)
        {
            OnlineLobbySnapshot previous = Room(0, 1, remoteReady: true, config: new OnlineLobbyConfig(0, 0, 1));
            OnlineLobbySnapshot current = Room(0, 1, config: new OnlineLobbyConfig(map, mode, 2));
            var output = new UiSfxCue[4];

            Assert.That(OnlineLobbyCueRules.Diff(previous, current, true, output), Is.EqualTo(1));
            Assert.That(output[0], Is.EqualTo(UiSfxCue.RoomConfigChanged));
        }

        [Test]
        public void Diff_InitialConfig_IsSilent()
        {
            OnlineLobbySnapshot current = Room(0, 1, config: new OnlineLobbyConfig(1, 1, 1));
            var output = new UiSfxCue[4];

            Assert.That(OnlineLobbyCueRules.Diff(Room(0, 1), current, true, output), Is.Zero);
        }

        [Test]
        public void Diff_PickAndReadyChanges_RespectOutputLength()
        {
            OnlineLobbySnapshot previous = Room(NoPick, 1);
            OnlineLobbySnapshot current = Room(0, 1, localReady: true);
            var output = new UiSfxCue[1];

            Assert.That(OnlineLobbyCueRules.Diff(previous, current, true, output), Is.EqualTo(1));
            Assert.That(output[0], Is.EqualTo(UiSfxCue.CharacterConfirm));
        }

        [Test]
        public void Diff_SamePickStateWithChangedSeatMetadata_IsSilent()
        {
            var current = new OnlineLobbySnapshot(OnlineLobbyPhase.Open, 2,
                new OnlineLobbySeat(PlayerId.Player2, 2, "Renamed", false, true),
                new OnlineLobbySeat(PlayerId.Player1, NoPick, "Local", true, false));
            var output = new UiSfxCue[4];

            Assert.That(OnlineLobbyCueRules.Diff(Room(NoPick, 1), current, true, output), Is.Zero);
        }

        [TestCase(true, UiSfxCue.PlayerJoined)]
        [TestCase(false, UiSfxCue.ConnectionLost)]
        public void Diff_RemoteSeatChanges_EmitCueEvenWithRemotePicksDisabled(bool joins, UiSfxCue expected)
        {
            OnlineLobbySnapshot fullRoom = Room(NoPick, 1);
            var localOnly = new OnlineLobbySnapshot(OnlineLobbyPhase.Open, 1, fullRoom.Seat0, default);
            var output = new UiSfxCue[4];

            int count = OnlineLobbyCueRules.Diff(joins ? localOnly : fullRoom,
                joins ? fullRoom : localOnly, false, output);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(output[0], Is.EqualTo(expected));
        }

        [Test]
        public void Diff_LocalExit_IsSilent()
        {
            OnlineLobbySnapshot fullRoom = Room(NoPick, NoPick);
            var remoteOnly = new OnlineLobbySnapshot(OnlineLobbyPhase.Open, 1, fullRoom.Seat1, default);
            var output = new UiSfxCue[4];

            Assert.That(OnlineLobbyCueRules.Diff(fullRoom, remoteOnly, true, output), Is.Zero);
            Assert.That(OnlineLobbyCueRules.Diff(fullRoom, default, true, output), Is.Zero);
        }

        private static OnlineLobbySnapshot Room(int localPick, int remotePick, OnlineLobbyPhase phase = OnlineLobbyPhase.Open,
            bool localReady = false, bool remoteReady = false, OnlineLobbyConfig config = default)
        {
            return new OnlineLobbySnapshot(phase, 2,
                new OnlineLobbySeat(PlayerId.Player1, localPick, "Local", true, true, localReady),
                new OnlineLobbySeat(PlayerId.Player2, remotePick, "Remote", false, false, remoteReady), config);
        }
    }
}
