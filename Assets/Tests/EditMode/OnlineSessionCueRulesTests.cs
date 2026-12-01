using AlienFarms.Audio;
using AlienFarms.Core;
using AlienFarms.Data;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class OnlineSessionCueRulesTests
    {
        [TestCase(OnlineSessionStatus.Ready, OnlineSessionStatus.Creating, false, false, UiSfxCue.CreateRoom)]
        [TestCase(OnlineSessionStatus.Ready, OnlineSessionStatus.Joining, false, false, UiSfxCue.JoinRoom)]
        [TestCase(OnlineSessionStatus.Ready, OnlineSessionStatus.Joining, false, true, UiSfxCue.None)]
        [TestCase(OnlineSessionStatus.Creating, OnlineSessionStatus.Ready, true, false, UiSfxCue.None)]
        [TestCase(OnlineSessionStatus.Joining, OnlineSessionStatus.Ready, true, false, UiSfxCue.None)]
        [TestCase(OnlineSessionStatus.Ready, OnlineSessionStatus.Ready, true, false, UiSfxCue.None)]
        public void OnStatusChanged_MapsCreateJoinAndFailures(OnlineSessionStatus previous, OnlineSessionStatus current,
            bool hasError, bool joiningIsRejoin, UiSfxCue expected)
        {
            UiSfxCue cue = OnlineSessionCueRules.OnStatusChanged(previous, current, hasError, joiningIsRejoin, roomWasOpen: false);

            Assert.That(cue, Is.EqualTo(expected));
        }

        [TestCase(OnlineSessionStatus.Creating, false, UiSfxCue.ConnectionSucceeded)]
        [TestCase(OnlineSessionStatus.Joining, false, UiSfxCue.ConnectionSucceeded)]
        [TestCase(OnlineSessionStatus.Joining, true, UiSfxCue.PlayerReconnected)]
        public void OnStatusChanged_EnteringSession_MapsConnectionCue(OnlineSessionStatus previous,
            bool joiningIsRejoin, UiSfxCue expected)
        {
            UiSfxCue cue = OnlineSessionCueRules.OnStatusChanged(previous, OnlineSessionStatus.InSession,
                hasError: false, joiningIsRejoin, roomWasOpen: false);

            Assert.That(cue, Is.EqualTo(expected));
        }

        [TestCase(true, true, UiSfxCue.ConnectionLost)]
        [TestCase(true, false, UiSfxCue.None)]
        [TestCase(false, true, UiSfxCue.None)]
        [TestCase(false, false, UiSfxCue.None)]
        public void OnStatusChanged_LeavingSession_RequiresErrorAndOpenRoom(bool hasError,
            bool roomWasOpen, UiSfxCue expected)
        {
            UiSfxCue cue = OnlineSessionCueRules.OnStatusChanged(OnlineSessionStatus.InSession,
                OnlineSessionStatus.Leaving, hasError, joiningIsRejoin: false, roomWasOpen);

            Assert.That(cue, Is.EqualTo(expected));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OnStatusChanged_Kicked_TakesPriorityRegardlessOfRoomPhase(bool roomWasOpen)
        {
            UiSfxCue cue = OnlineSessionCueRules.OnStatusChanged(OnlineSessionStatus.InSession,
                OnlineSessionStatus.Leaving, hasError: true, joiningIsRejoin: false, roomWasOpen, wasKicked: true);

            Assert.That(cue, Is.EqualTo(UiSfxCue.Kicked));
        }

        [TestCase(false, UiSfxCue.BrowserJoin)]
        [TestCase(true, UiSfxCue.None)]
        public void OnStatusChanged_JoiningFromBrowser_OnlyEmitsBrowserJoinForNewJoin(
            bool joiningIsRejoin, UiSfxCue expected)
        {
            UiSfxCue cue = OnlineSessionCueRules.OnStatusChanged(OnlineSessionStatus.Ready,
                OnlineSessionStatus.Joining, hasError: false, joiningIsRejoin, roomWasOpen: false, fromBrowser: true);

            Assert.That(cue, Is.EqualTo(expected));
        }

        [TestCase(ChatLineKind.Joined, false, UiSfxCue.ChatNotice)]
        [TestCase(ChatLineKind.Ready, true, UiSfxCue.ChatNotice)]
        [TestCase(ChatLineKind.Text, true, UiSfxCue.ChatSent)]
        [TestCase(ChatLineKind.Phrase, true, UiSfxCue.ChatSent)]
        [TestCase(ChatLineKind.Text, false, UiSfxCue.ChatMessage)]
        [TestCase(ChatLineKind.Phrase, false, UiSfxCue.ChatMessage)]
        public void ForLine_MapsChatCue(ChatLineKind kind, bool isLocal, UiSfxCue expected)
        {
            var line = new ChatLine(1, kind, PlayerId.Player1, 0, "", "", "", 0, isLocal);

            Assert.That(LobbyChatCueRules.ForLine(line), Is.EqualTo(expected));
        }

        [TestCase(OnlineSessionStatus.Ready, OnlineSessionErrorKeys.HostLeft, true)]
        [TestCase(OnlineSessionStatus.Ready, OnlineSessionErrorKeys.ConnectionLost, true)]
        [TestCase(OnlineSessionStatus.InSession, OnlineSessionErrorKeys.HostLeft, false)]
        [TestCase(OnlineSessionStatus.InSession, OnlineSessionErrorKeys.ConnectionLost, false)]
        [TestCase(OnlineSessionStatus.Ready, OnlineSessionErrorKeys.ConnectionFailed, false)]
        [TestCase(OnlineSessionStatus.Ready, "", false)]
        [TestCase(OnlineSessionStatus.Ready, null, false)]
        public void IsArrivalNotice_RequiresDisconnectErrorOutsideSession(OnlineSessionStatus status,
            string errorKey, bool expected)
        {
            Assert.That(OnlineSessionCueRules.IsArrivalNotice(status, errorKey), Is.EqualTo(expected));
        }
    }
}
