using AlienFarms.Core;
using AlienFarms.Menu;
using AlienFarms.UI;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    /// <summary>Online menu rules: state -> screen table, busy labels, busy cancel and room hints.</summary>
    public sealed class OnlineMenuRulesTests
    {
        private const OnlineLobbyPhase Unavailable = OnlineLobbyPhase.Unavailable;
        private const OnlineLobbyPhase Open = OnlineLobbyPhase.Open;
        private const OnlineLobbyPhase Starting = OnlineLobbyPhase.Starting;

        [TestCase(OnlineHubIntent.Hub, OnlineScreen.Hub)]
        [TestCase(OnlineHubIntent.Join, OnlineScreen.Join)]
        [TestCase(OnlineHubIntent.Browse, OnlineScreen.Browse)]
        [TestCase(OnlineHubIntent.Create, OnlineScreen.Create)]
        public void Resolve_ReadyUsesHubIntent(OnlineHubIntent intent, OnlineScreen expected)
        {
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.Ready, Unavailable, intent), Is.EqualTo(expected));
        }

        [TestCase(OnlineHubIntent.Browse)]
        [TestCase(OnlineHubIntent.Create)]
        public void Resolve_SessionAndProfileTakePrecedence(OnlineHubIntent intent)
        {
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.SignedOut, Unavailable, intent),
                Is.EqualTo(OnlineScreen.Hub));
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.Joining, Unavailable, intent),
                Is.EqualTo(OnlineScreen.Busy));
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.InSession, Open, intent),
                Is.EqualTo(OnlineScreen.Room));
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.Ready, Unavailable, intent, needsFirstRun: true),
                Is.EqualTo(OnlineScreen.Profile));
        }

        [TestCase(Open, true, true, false, false, true)]
        [TestCase(Open, false, true, false, false, false)]
        [TestCase(Open, true, false, false, false, false)]
        [TestCase(Open, true, true, true, false, false)]
        [TestCase(Open, true, true, false, true, false)]
        [TestCase(Starting, true, true, false, false, false)]
        public void CanKick_RequiresHostAndOccupiedRemoteGuest(OnlineLobbyPhase phase, bool host, bool occupied,
            bool localSeat, bool hostSeat, bool expected)
        {
            var seat = new OnlineLobbySeat(PlayerId.Player2, 0, null, localSeat, hostSeat);
            Assert.That(OnlineMenuRules.CanKick(phase, host, occupied, seat), Is.EqualTo(expected));
        }

        [TestCase(Open, false, true, true)]
        [TestCase(Open, true, true, false)]
        [TestCase(Open, false, false, false)]
        [TestCase(Starting, false, true, false)]
        public void ReadyButtonVisible_RequiresSeatedGuestInOpenRoom(OnlineLobbyPhase phase, bool host,
            bool seated, bool expected)
        {
            Assert.That(OnlineMenuRules.ReadyButtonVisible(phase, host, seated), Is.EqualTo(expected));
        }

        [TestCase(true, false, true, true, true, OnlineRoomFocusTarget.Leave)]
        [TestCase(false, false, true, true, false, OnlineRoomFocusTarget.Card)]
        [TestCase(false, true, false, true, false, OnlineRoomFocusTarget.Ready)]
        [TestCase(false, false, false, true, false, OnlineRoomFocusTarget.Ready)]
        [TestCase(false, false, false, false, true, OnlineRoomFocusTarget.Start)]
        [TestCase(false, false, false, false, false, OnlineRoomFocusTarget.Leave)]
        public void RoomFocusTarget_UsesAvailableRoomControls(bool readOnly, bool locked, bool card,
            bool ready, bool start, OnlineRoomFocusTarget expected)
        {
            Assert.That(OnlineMenuRules.RoomFocusTarget(readOnly, locked, card, ready, start), Is.EqualTo(expected));
        }

        [TestCase(true, false, false, LocalizationKeys.OnlineRoomNeedReady)]
        [TestCase(true, true, false, null)]
        [TestCase(false, false, false, null)]
        [TestCase(false, true, true, LocalizationKeys.OnlineRoomWaitingHost)]
        public void HintKey_UsesExplicitReadyAfterBothPicks(bool host, bool rivalReady, bool localReady, string key)
        {
            Assert.That(OnlineMenuRules.HintKey(Open, 2, true, host, rivalReady, localReady), Is.EqualTo(key));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Resolve_LoadingProfileBlocksHubAndJoin(bool wantsJoin)
        {
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.Ready, Unavailable, wantsJoin,
                profileLoad: ProfileLoadState.Loading), Is.EqualTo(OnlineScreen.Busy));
            Assert.That(OnlineMenuRules.BusyKey(OnlineSessionStatus.Ready, Unavailable, ProfileLoadState.Loading),
                Is.EqualTo(LocalizationKeys.ProfileStateLoading));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Resolve_FirstRunTakesPrecedenceOverHubAndJoin(bool wantsJoin)
        {
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.Ready, Unavailable, wantsJoin,
                ProfileScreenMode.None, needsFirstRun: true), Is.EqualTo(OnlineScreen.Profile));
        }

        [TestCase(OnlineSessionStatus.SignedOut, Unavailable, OnlineScreen.Hub)]
        [TestCase(OnlineSessionStatus.Ready, Unavailable, OnlineScreen.Profile)]
        [TestCase(OnlineSessionStatus.SigningIn, Unavailable, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Creating, Unavailable, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Unavailable, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Leaving, Unavailable, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.InSession, Open, OnlineScreen.Room)]
        [TestCase(OnlineSessionStatus.InSession, Starting, OnlineScreen.Busy)]
        public void Resolve_EditIsOnlyAvailableWhenReady(OnlineSessionStatus status, OnlineLobbyPhase phase, OnlineScreen expected)
        {
            Assert.That(OnlineMenuRules.Resolve(status, phase, false, ProfileScreenMode.Edit), Is.EqualTo(expected));
        }

        [TestCase(OnlineSessionStatus.SigningIn, Unavailable, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Unavailable, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.InSession, Open, OnlineScreen.Room)]
        [TestCase(OnlineSessionStatus.InSession, Starting, OnlineScreen.Busy)]
        public void Resolve_BusyAndRoomTakePrecedenceOverFirstRun(OnlineSessionStatus status, OnlineLobbyPhase phase, OnlineScreen expected)
        {
            Assert.That(OnlineMenuRules.Resolve(status, phase, true,
                ProfileScreenMode.Edit, needsFirstRun: true), Is.EqualTo(expected));
        }

        // Full table: every status x lobby phase x wantsJoin.
        [TestCase(OnlineSessionStatus.SignedOut, Unavailable, false, OnlineScreen.Hub)]
        [TestCase(OnlineSessionStatus.SignedOut, Unavailable, true, OnlineScreen.Join)]
        [TestCase(OnlineSessionStatus.SignedOut, Open, false, OnlineScreen.Hub)]
        [TestCase(OnlineSessionStatus.SignedOut, Open, true, OnlineScreen.Join)]
        [TestCase(OnlineSessionStatus.SignedOut, Starting, false, OnlineScreen.Hub)]
        [TestCase(OnlineSessionStatus.SignedOut, Starting, true, OnlineScreen.Join)]
        [TestCase(OnlineSessionStatus.SigningIn, Unavailable, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.SigningIn, Unavailable, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.SigningIn, Open, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.SigningIn, Open, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.SigningIn, Starting, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.SigningIn, Starting, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Ready, Unavailable, false, OnlineScreen.Hub)]
        [TestCase(OnlineSessionStatus.Ready, Unavailable, true, OnlineScreen.Join)]
        [TestCase(OnlineSessionStatus.Ready, Open, false, OnlineScreen.Hub)]
        [TestCase(OnlineSessionStatus.Ready, Open, true, OnlineScreen.Join)]
        [TestCase(OnlineSessionStatus.Ready, Starting, false, OnlineScreen.Hub)]
        [TestCase(OnlineSessionStatus.Ready, Starting, true, OnlineScreen.Join)]
        [TestCase(OnlineSessionStatus.Creating, Unavailable, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Creating, Unavailable, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Creating, Open, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Creating, Open, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Creating, Starting, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Creating, Starting, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Unavailable, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Unavailable, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Open, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Open, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Starting, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Joining, Starting, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.InSession, Unavailable, false, OnlineScreen.Room)]
        [TestCase(OnlineSessionStatus.InSession, Unavailable, true, OnlineScreen.Room)]
        [TestCase(OnlineSessionStatus.InSession, Open, false, OnlineScreen.Room)]
        [TestCase(OnlineSessionStatus.InSession, Open, true, OnlineScreen.Room)]
        [TestCase(OnlineSessionStatus.InSession, Starting, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.InSession, Starting, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Leaving, Unavailable, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Leaving, Unavailable, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Leaving, Open, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Leaving, Open, true, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Leaving, Starting, false, OnlineScreen.Busy)]
        [TestCase(OnlineSessionStatus.Leaving, Starting, true, OnlineScreen.Busy)]
        public void Resolve_MapsStateToScreen(OnlineSessionStatus status, OnlineLobbyPhase phase, bool wantsJoin, OnlineScreen expected)
        {
            Assert.That(OnlineMenuRules.Resolve(status, phase, wantsJoin), Is.EqualTo(expected));
        }

        [TestCase(OnlineSessionStatus.SignedOut, Unavailable, null)]
        [TestCase(OnlineSessionStatus.SigningIn, Unavailable, LocalizationKeys.OnlineBusySigningIn)]
        [TestCase(OnlineSessionStatus.Ready, Unavailable, null)]
        [TestCase(OnlineSessionStatus.Ready, Starting, null)]
        [TestCase(OnlineSessionStatus.Creating, Unavailable, LocalizationKeys.OnlineBusyCreating)]
        [TestCase(OnlineSessionStatus.Joining, Unavailable, LocalizationKeys.OnlineBusyJoining)]
        [TestCase(OnlineSessionStatus.InSession, Unavailable, null)]
        [TestCase(OnlineSessionStatus.InSession, Open, null)]
        [TestCase(OnlineSessionStatus.InSession, Starting, LocalizationKeys.OnlineBusyStarting)]
        [TestCase(OnlineSessionStatus.Leaving, Unavailable, LocalizationKeys.OnlineBusyLeaving)]
        [TestCase(OnlineSessionStatus.Leaving, Starting, LocalizationKeys.OnlineBusyLeaving)]
        public void BusyKey_MatchesStatus(OnlineSessionStatus status, OnlineLobbyPhase phase, string expected)
        {
            Assert.That(OnlineMenuRules.BusyKey(status, phase), Is.EqualTo(expected));
        }

        [Test]
        public void BusyKey_IsSetForEveryBusyScreen()
        {
            foreach (OnlineSessionStatus status in System.Enum.GetValues(typeof(OnlineSessionStatus)))
            {
                foreach (OnlineLobbyPhase phase in System.Enum.GetValues(typeof(OnlineLobbyPhase)))
                {
                    bool busy = OnlineMenuRules.Resolve(status, phase, false) == OnlineScreen.Busy;
                    string key = OnlineMenuRules.BusyKey(status, phase);
                    Assert.That(key != null, Is.EqualTo(busy), $"{status}/{phase}");
                }
            }
        }

        [TestCase(OnlineSessionStatus.SignedOut, false)]
        [TestCase(OnlineSessionStatus.SigningIn, true)]
        [TestCase(OnlineSessionStatus.Ready, false)]
        [TestCase(OnlineSessionStatus.Creating, true)]
        [TestCase(OnlineSessionStatus.Joining, true)]
        [TestCase(OnlineSessionStatus.InSession, false)]
        [TestCase(OnlineSessionStatus.Leaving, false)]
        public void CanCancelBusy_WithoutProfileLoading(OnlineSessionStatus status, bool expected)
        {
            Assert.That(OnlineMenuRules.CanCancelBusy(status), Is.EqualTo(expected));
        }

        [Test]
        public void CanCancelBusy_WhenReadyAndLoadingProfile()
        {
            Assert.That(OnlineMenuRules.CanCancelBusy(OnlineSessionStatus.Ready, ProfileLoadState.Loading), Is.True);
            Assert.That(OnlineMenuRules.WantsJoinAfterCancelBusy(
                OnlineSessionStatus.Ready, true, ProfileLoadState.Loading), Is.False);
        }

        [TestCase(OnlineSessionStatus.Joining, true, false)]
        [TestCase(OnlineSessionStatus.Joining, false, false)]
        [TestCase(OnlineSessionStatus.Creating, true, false)]
        [TestCase(OnlineSessionStatus.SigningIn, true, false)]
        [TestCase(OnlineSessionStatus.Ready, true, true)]
        [TestCase(OnlineSessionStatus.SignedOut, true, true)]
        [TestCase(OnlineSessionStatus.Ready, false, false)]
        public void WantsJoinAfterCancelBusy_ClearsOnCancelledOperations(OnlineSessionStatus status, bool wantsJoin, bool expected)
        {
            Assert.That(OnlineMenuRules.WantsJoinAfterCancelBusy(status, wantsJoin), Is.EqualTo(expected));
        }

        [TestCase(false, false, false)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        public void OpensOnlineOnLoad_InSessionOrAfterOnlineMatch(bool inSession, bool returnRequested, bool expected)
        {
            Assert.That(OnlineMenuRules.OpensOnlineOnLoad(inSession, returnRequested), Is.EqualTo(expected));
        }

        [Test]
        public void ReturnFromOnlineMatch_LandsOnHub()
        {
            // The NetworkRoot was torn down: signed in but out of the session.
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.Ready, Unavailable, false), Is.EqualTo(OnlineScreen.Hub));
        }

        [Test]
        public void CancelJoin_ReturnsToHub()
        {
            // Join screen -> Joining (busy) -> Cancel -> the service leaves back to Ready.
            bool wantsJoin = OnlineMenuRules.WantsJoinAfterCancelBusy(OnlineSessionStatus.Joining, true);
            Assert.That(OnlineMenuRules.Resolve(OnlineSessionStatus.Ready, Unavailable, wantsJoin), Is.EqualTo(OnlineScreen.Hub));
        }

        [TestCase(Unavailable, 2, true, true, LocalizationKeys.OnlineRoomSyncing)]
        [TestCase(Unavailable, 0, false, false, LocalizationKeys.OnlineRoomSyncing)]
        [TestCase(Open, 0, false, true, LocalizationKeys.OnlineRoomWaitingPlayer)]
        [TestCase(Open, 1, false, true, LocalizationKeys.OnlineRoomWaitingPlayer)]
        [TestCase(Open, 1, false, false, LocalizationKeys.OnlineRoomWaitingPlayer)]
        [TestCase(Open, 2, false, true, LocalizationKeys.OnlineRoomNeedPicks)]
        [TestCase(Open, 2, false, false, LocalizationKeys.OnlineRoomNeedPicks)]
        [TestCase(Open, 2, true, false, LocalizationKeys.OnlineRoomWaitingHost)]
        [TestCase(Open, 2, true, true, null)]
        public void HintKey_ShowsWhatIsMissing(OnlineLobbyPhase phase, int seats, bool allPicked, bool isHost, string expected)
        {
            Assert.That(OnlineMenuRules.HintKey(phase, seats, allPicked, isHost), Is.EqualTo(expected));
        }

        [TestCase(true, 120.0, 100.0, true)]
        [TestCase(true, 100.5, 100.0, true)]
        [TestCase(true, 100.0, 100.0, false)]
        [TestCase(true, 90.0, 100.0, false)]
        [TestCase(false, 120.0, 100.0, false)]
        [TestCase(false, 0.0, 100.0, false)]
        public void ShowsRejoin_OnlyWithAnUnexpiredOffer(bool hasOffer, double expiresAt, double now, bool expected)
        {
            Assert.That(OnlineMenuRules.ShowsRejoin(hasOffer, expiresAt, now), Is.EqualTo(expected));
        }

        [TestCase(120.0, 100.0, 20)]
        [TestCase(119.2, 100.0, 20)]
        [TestCase(100.01, 100.0, 1)]
        [TestCase(100.0, 100.0, 0)]
        [TestCase(95.0, 100.0, 0)]
        public void RejoinSecondsLeft_RoundsUpAndClampsAtZero(double expiresAt, double now, int expected)
        {
            Assert.That(OnlineMenuRules.RejoinSecondsLeft(expiresAt, now), Is.EqualTo(expected));
        }
    }
}
