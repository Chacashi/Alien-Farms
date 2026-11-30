using AlienFarms.Core;

namespace AlienFarms.UI
{
    /// <summary>
    /// String Table Collection names and entry keys. Code-driven texts use these as LocalizedString defaults;
    /// the editor setup tool seeds every key listed here.
    /// </summary>
    public static class LocalizationKeys
    {
        public const string UiTable = "UI";
        public const string HowToPlayTable = "HowToPlay";

        /// <summary>PlayerPrefs key where the selected locale is persisted.</summary>
        public const string LocalePlayerPrefsKey = "AlienFarms.Locale";

        public const string SpanishCode = "es";
        public const string EnglishCode = "en";

        // UI table.
        public const string CommonBack = "common.back";
        public const string CommonOptions = "common.options";
        public const string CommonHowToPlay = "common.how_to_play";
        public const string CommonBackToTitle = "common.back_to_title";
        public const string CommonP1 = "common.p1";
        public const string CommonP2 = "common.p2";
        public const string CommonPressToJoin = "common.press_to_join";
        public const string TitlePlay = "title.play";
        public const string TitleQuit = "title.quit";
        public const string TitleCredits = "title.credits";
        public const string CreditsHeader = "credits.header";
        public const string CreditsTeam = "credits.team";
        public const string CreditsThanks = "credits.thanks";
        public const string SelectHeader = "select.header";
        public const string SelectHints = "select.hints";
        public const string SelectChoosing = "select.choosing";
        public const string SelectReady = "select.ready";
        public const string SelectTakenBy = "select.taken_by";
        public const string LoadingLabel = "loading.label";
        public const string GameplayJoinPrompt = "gameplay.join_prompt";
        public const string PauseHoldHint = "pause.hold_hint";
        public const string PauseTitle = "pause.title";
        public const string PauseSubtitle = "pause.subtitle";
        public const string PauseResume = "pause.resume";
        public const string PauseRestart = "pause.restart";
        public const string MatchGo = "match.go";
        public const string ResultsWinner = "results.winner";
        public const string ResultsDraw = "results.draw";
        public const string ResultsRematch = "results.rematch";
        public const string OptionsTitle = "options.title";
        public const string OptionsMaster = "options.master";
        public const string OptionsMusic = "options.music";
        public const string OptionsSfx = "options.sfx";
        public const string OptionsMuteAll = "options.mute_all";
        public const string OptionsLanguage = "options.language";

        // UI table: online room (task 2.2).
        public const string TitlePlayOnline = "title.play_online";
        public const string OnlineHeader = "online.header";
        public const string OnlineHubSignedInAs = "online.hub.signed_in_as";
        public const string OnlineHubCreate = "online.hub.create";
        public const string OnlineHubBrowse = "online.hub.browse";
        public const string OnlineBrowseHeader = "online.browse.header";
        public const string OnlineBrowseRefresh = "online.browse.refresh";
        public const string OnlineBrowseRefreshWait = "online.browse.refresh_wait";
        public const string OnlineBrowseLoading = "online.browse.loading";
        public const string OnlineBrowseEmpty = "online.browse.empty";
        public const string OnlineBrowsePage = "online.browse.page";
        public const string OnlineBrowseCapacity = "online.browse.capacity";
        public const string OnlineBrowsePrev = "online.browse.prev";
        public const string OnlineBrowseNext = "online.browse.next";
        public const string OnlineBrowseFilterMap = "online.browse.filter_map";
        public const string OnlineBrowseFilterMode = "online.browse.filter_mode";
        public const string OnlineBrowseFilterAny = "online.browse.filter_any";
        public const string OnlineBrowseKicked = "online.browse.kicked";
        public const string OnlineBrowseJoinCode = "online.browse.join_code";
        public const string OnlineCreateHeader = "online.create.header";
        public const string OnlineCreateName = "online.create.name";
        public const string OnlineCreateNameDefault = "online.create.name_default";
        public const string OnlineCreateVisibility = "online.create.visibility";
        public const string OnlineCreatePublic = "online.create.public";
        public const string OnlineCreatePrivate = "online.create.private";
        public const string OnlineCreateMaxPlayers = "online.create.max_players";
        public const string OnlineCreateConfirm = "online.create.confirm";
        public const string OnlineConfigMap = "online.config.map";
        public const string OnlineConfigMode = "online.config.mode";
        public const string OnlineRoomCapacity = "online.room.capacity";
        public const string OnlineRoomReady = "online.room.ready";
        public const string OnlineRoomUnready = "online.room.unready";
        public const string OnlineRoomNeedReady = "online.room.need_ready";
        public const string OnlineRoomReadyReset = "online.room.ready_reset";
        public const string OnlineRoomKick = "online.room.kick";
        public const string OnlineRoomKickConfirm = "online.room.kick_confirm";
        public const string ChatHeader = "chat.header";
        public const string ChatInputPlaceholder = "chat.input.placeholder";
        public const string ChatSend = "chat.send";
        public const string ChatPhraseReady = "chat.phrase.ready";
        public const string ChatPhraseWait = "chat.phrase.wait";
        public const string ChatPhraseGg = "chat.phrase.gg";
        public const string ChatPhraseHello = "chat.phrase.hello";
        public const string ChatSystemJoined = "chat.system.joined";
        public const string ChatSystemLeft = "chat.system.left";
        public const string ChatSystemReady = "chat.system.ready";
        public const string ChatSystemMapChanged = "chat.system.map_changed";
        public const string ChatSystemModeChanged = "chat.system.mode_changed";
        public const string ChatSystemKicked = "chat.system.kicked";
        public const string ChatErrorTooFast = ChatRejectKeys.TooFast;
        public const string ChatErrorUnavailable = ChatRejectKeys.Unavailable;
        public const string OnlineBadgeReady = "online.badge.ready";
        public const string MapFarmName = "map.farm.name";
        public const string MapJunkyardName = "map.junkyard.name";
        public const string ModeClassicName = "mode.classic.name";
        public const string ModeBlitzName = "mode.blitz.name";
        public const string ModeCalmName = "mode.calm.name";

        public const string OnlineHubJoin = "online.hub.join";
        public const string OnlineJoinPrompt = "online.join.prompt";
        public const string OnlineJoinConfirm = "online.join.confirm";
        public const string OnlineRoomCode = "online.room.code";
        public const string OnlineRoomStart = "online.room.start";
        public const string OnlineRoomLeave = "online.room.leave";
        public const string OnlineRoomWaitingPlayer = "online.room.waiting_player";
        public const string OnlineRoomWaitingHost = "online.room.waiting_host";
        public const string OnlineRoomNeedPicks = "online.room.need_picks";
        public const string OnlineRoomSyncing = "online.room.syncing";
        public const string OnlineBadgeHost = "online.badge.host";
        public const string OnlineBadgeYou = "online.badge.you";
        public const string OnlineBusySigningIn = "online.busy.signing_in";
        public const string OnlineBusyCreating = "online.busy.creating";
        public const string OnlineBusyJoining = "online.busy.joining";
        public const string OnlineBusyLeaving = "online.busy.leaving";
        public const string OnlineBusyStarting = "online.busy.starting";
        public const string OnlineBusyCancel = "online.busy.cancel";

        // UI table: connection status, rejoin and name (task 2.7).
        public const string OnlineStatusReconnecting = "online.status.reconnecting";
        public const string OnlineStatusReturned = "online.status.returned";
        public const string OnlineStatusLeft = "online.status.left";
        public const string OnlineStatusTimedOut = "online.status.timed_out";
        public const string OnlineHubRejoin = "online.hub.rejoin";
        public const string OnlineHubNameLabel = "online.hub.name_label";
        public const string OnlineHubNamePlaceholder = "online.hub.name_placeholder";

        // UI table: title stats (task 2.2, written from 2.8).
        public const string StatsHeader = "stats.header";
        public const string StatsMatches = "stats.matches";
        public const string StatsWins = "stats.wins";
        public const string StatsDraws = "stats.draws";
        public const string StatsLosses = "stats.losses";
        public const string StatsAnimals = "stats.animals";
        public const string StatsTackles = "stats.tackles";
        public const string StatsEmptyHint = "stats.empty_hint";
        public const string StatsSaved = "stats.saved";

        // UI table: cloud stats save badge, rival stats, forfeit (task 2.8).
        public const string StatsSaving = "stats.saving";
        public const string StatsSaveFailed = "stats.save_failed";
        /// <summary>{0} = matches, {1} = wins, {2} = draws, {3} = losses.</summary>
        public const string StatsRival = "stats.rival";
        /// <summary>Menu notice after the host left during Playing (the client recorded a win).</summary>
        public const string StatsHostLeftWin = "stats.host_left_win";
        /// <summary>Results subtitle on a forfeit; {0} = the player who left.</summary>
        public const string ResultsForfeit = "results.forfeit";

        // UI table: cloud stats errors. Values come from PlayerProgressErrorKeys (single source of truth).
        public const string StatsErrorOffline = PlayerProgressErrorKeys.Offline;
        public const string StatsErrorRateLimited = PlayerProgressErrorKeys.RateLimited;
        public const string StatsErrorUnavailable = PlayerProgressErrorKeys.Unavailable;
        public const string StatsErrorSignedOut = PlayerProgressErrorKeys.SignedOut;
        public const string StatsErrorNewerSchema = PlayerProgressErrorKeys.NewerSchema;
        public const string StatsErrorCorrupt = PlayerProgressErrorKeys.Corrupt;
        public const string StatsErrorUnknown = PlayerProgressErrorKeys.Unknown;

        // UI table: voice chat (S14).
        public const string VoiceStateNoVoice = "voice.state.no_voice";
        public const string VoiceStateInRange = "voice.state.in_range";
        public const string VoiceStateOutOfRange = "voice.state.out_of_range";
        public const string VoiceErrorCredentials = "voice.error.credentials";
        public const string VoiceErrorLogin = "voice.error.login";
        public const string VoiceErrorJoin = "voice.error.join";
        public const string VoiceErrorRecoverFailed = "voice.error.recover_failed";
        public const string VoiceLabelMic = "voice.label.mic";
        public const string VoiceLabelRivalVolume = "voice.label.rival_volume";
        public const string VoiceLabelMuteRival = "voice.label.mute_rival";
        public const string VoiceLabelRivalMuted = "voice.label.rival_muted";

        // Account (Google login)
        public const string AccountErrorNotConfigured = AccountErrorKeys.NotConfigured;
        public const string AccountErrorBusy = AccountErrorKeys.Busy;
        public const string AccountErrorBrowserFailed = AccountErrorKeys.BrowserFailed;
        public const string AccountErrorTimeout = AccountErrorKeys.Timeout;
        public const string AccountErrorDenied = AccountErrorKeys.Denied;
        public const string AccountErrorGoogleFailed = AccountErrorKeys.GoogleFailed;
        public const string AccountErrorTokenRejected = AccountErrorKeys.TokenRejected;
        public const string AccountErrorProviderNotConfigured = AccountErrorKeys.ProviderNotConfigured;
        public const string AccountErrorOtherGoogleLinked = AccountErrorKeys.OtherGoogleLinked;
        public const string AccountErrorSwitchFailed = AccountErrorKeys.SwitchFailed;
        public const string AccountErrorSignOutFailed = AccountErrorKeys.SignOutFailed;
        public const string AccountInfoLinked = AccountErrorKeys.Linked;
        public const string AccountInfoSwitched = AccountErrorKeys.Switched;
        public const string AccountInfoSignedOut = AccountErrorKeys.SignedOut;
        public const string AccountInfoSessionExpired = AccountErrorKeys.SessionExpired;
        public const string AccountLabelSignInGoogle = "account.label.sign_in_google";
        public const string AccountLabelSignOut = "account.label.sign_out";
        public const string AccountLabelCancel = "account.label.cancel";
        public const string AccountLabelWorking = "account.label.working";
        public const string AccountLabelChecking = "account.label.checking";
        public const string AccountStatusGuest = "account.status.guest";
        public const string AccountStatusGoogle = "account.status.google";
        public const string AccountStatusWaitingBrowser = "account.status.waiting_browser";

        // UI table: Friends and session invitations (S14).
        public const string FriendsErrorSelf = FriendsErrorKeys.Self;
        public const string FriendsErrorAlreadyFriends = FriendsErrorKeys.AlreadyFriends;
        public const string FriendsErrorRequestExists = FriendsErrorKeys.RequestExists;
        public const string FriendsErrorBlocked = FriendsErrorKeys.Blocked;
        public const string FriendsErrorNotFriend = FriendsErrorKeys.NotFriend;
        public const string FriendsErrorNotEnabled = FriendsErrorKeys.NotEnabled;
        public const string FriendsErrorNetwork = FriendsErrorKeys.Network;
        public const string FriendsErrorPayload = FriendsErrorKeys.Payload;
        public const string FriendsErrorRateLimited = FriendsErrorKeys.RateLimited;
        public const string FriendsErrorLimitReached = FriendsErrorKeys.LimitReached;
        public const string FriendsErrorUnknown = FriendsErrorKeys.Unknown;
        public const string FriendsInfoInviteSent = FriendsErrorKeys.InviteSent;
        public const string FriendsInfoRequestSent = FriendsErrorKeys.RequestSent;
        public const string FriendsInfoFriendAdded = FriendsErrorKeys.FriendAdded;
        public const string FriendsInfoRequestDeclined = FriendsErrorKeys.RequestDeclined;
        public const string FriendsInfoRequestCanceled = FriendsErrorKeys.RequestCanceled;
        public const string FriendsInfoListRefreshed = FriendsErrorKeys.ListRefreshed;
        public const string FriendsStatusInitializing = "friends.status.initializing";
        public const string FriendsLabelRefresh = "friends.label.refresh";
        public const string FriendsPresenceUnknown = "friends.presence.unknown";
        public const string FriendsPresenceOnline = "friends.presence.online";
        public const string FriendsPresenceBusy = "friends.presence.busy";
        public const string FriendsPresenceAway = "friends.presence.away";
        public const string FriendsPresenceInvisible = "friends.presence.invisible";
        public const string FriendsPresenceOffline = "friends.presence.offline";
        public const string FriendsActivityHub = "friends.activity.hub";
        public const string FriendsActivityRoom = "friends.activity.room";
        public const string FriendsActivityMatch = "friends.activity.match";
        public const string FriendsLabelTitle = "friends.label.title";
        public const string FriendsLabelPlayerId = "friends.label.player_id";
        public const string FriendsLabelCopyId = "friends.label.copy_id";
        public const string FriendsLabelAdd = "friends.label.add";
        public const string FriendsLabelRequests = "friends.label.requests";
        public const string FriendsLabelAccept = "friends.label.accept";
        public const string FriendsLabelDecline = "friends.label.decline";
        public const string FriendsLabelCancel = "friends.label.cancel";
        public const string FriendsLabelInvite = "friends.label.invite";
        public const string FriendsLabelInviteOffer = "friends.label.invite_offer";

        // UI table: online errors. Values come from OnlineSessionErrorKeys (single source of truth).
        public const string OnlineErrorSignInFailed = OnlineSessionErrorKeys.SignInFailed;
        public const string OnlineErrorServicesUnavailable = OnlineSessionErrorKeys.ServicesUnavailable;
        public const string OnlineErrorNoConnection = OnlineSessionErrorKeys.NoConnection;
        public const string OnlineErrorRateLimited = OnlineSessionErrorKeys.RateLimited;
        public const string OnlineErrorInvalidCode = OnlineSessionErrorKeys.InvalidCode;
        public const string OnlineErrorSessionNotFound = OnlineSessionErrorKeys.SessionNotFound;
        public const string OnlineErrorSessionFull = OnlineSessionErrorKeys.SessionFull;
        public const string OnlineErrorProtocolMismatch = OnlineSessionErrorKeys.ProtocolMismatch;
        public const string OnlineErrorAlreadyConnected = OnlineSessionErrorKeys.AlreadyConnected;
        public const string OnlineErrorNotSessionMember = OnlineSessionErrorKeys.NotSessionMember;
        public const string OnlineErrorHostLeft = OnlineSessionErrorKeys.HostLeft;
        public const string OnlineErrorConnectionLost = OnlineSessionErrorKeys.ConnectionLost;
        public const string OnlineErrorReconnectDenied = OnlineSessionErrorKeys.ReconnectDenied;
        public const string OnlineErrorRejoinExpired = OnlineSessionErrorKeys.RejoinExpired;
        public const string OnlineErrorInviteExpired = OnlineSessionErrorKeys.InviteExpired;
        public const string OnlineErrorRelayFailed = OnlineSessionErrorKeys.RelayFailed;
        public const string OnlineErrorConnectionFailed = OnlineSessionErrorKeys.ConnectionFailed;
        public const string OnlineErrorJoinFailed = OnlineSessionErrorKeys.JoinFailed;
        public const string OnlineErrorAlreadyInSession = OnlineSessionErrorKeys.AlreadyInSession;
        public const string OnlineErrorBusy = OnlineSessionErrorKeys.Busy;
        public const string OnlineErrorNotConfigured = OnlineSessionErrorKeys.NotConfigured;
        public const string OnlineErrorUnknown = OnlineSessionErrorKeys.Unknown;
        public const string OnlineErrorCharacterTaken = OnlineSessionErrorKeys.CharacterTaken;
        public const string OnlineErrorNotSeated = OnlineSessionErrorKeys.NotSeated;
        public const string OnlineErrorCannotStart = OnlineSessionErrorKeys.CannotStart;
        public const string OnlineErrorKicked = OnlineSessionErrorKeys.Kicked;
        public const string OnlineErrorNotReady = OnlineSessionErrorKeys.NotReady;
        public const string OnlineErrorStartFailed = OnlineSessionErrorKeys.StartFailed;

        public const string ProfileTitleEdit = "profile.title.edit";
        public const string ProfileTitleFirstRun = "profile.title.first_run";
        public const string ProfileSubtitleFirstRun = "profile.subtitle.first_run";
        public const string ProfileLabelNickname = "profile.label.nickname";
        public const string ProfileLabelAvatar = "profile.label.avatar";
        public const string ProfileLabelDescription = "profile.label.description";
        public const string ProfileLabelStatus = "profile.label.status";
        public const string ProfileLabelBirthday = "profile.label.birthday";
        public const string ProfileLabelNoBirthday = "profile.label.no_birthday";
        public const string ProfileButtonSave = "profile.button.save";
        public const string ProfileButtonConfirm = "profile.button.confirm";
        public const string ProfileButtonSkip = "profile.button.skip";
        public const string ProfileButtonBack = "profile.button.back";
        public const string ProfileButtonRetry = "profile.button.retry";
        public const string ProfileButtonEdit = "profile.button.edit";
        public const string ProfileButtonOpen = "profile.button.open";
        public const string ProfileStateLoading = "profile.state.loading";
        public const string ProfileStateSaving = "profile.state.saving";
        public const string ProfileStateOffline = "profile.state.offline";
        public const string ProfileStateComplete = "profile.state.complete";
        public const string ProfileInfoSaved = ProfileErrorKeys.Saved;
        public const string ProfileErrorNicknameShort = ProfileErrorKeys.NicknameShort;
        public const string ProfileErrorNicknameInvalid = ProfileErrorKeys.NicknameInvalid;
        public const string ProfileErrorBirthdayInvalid = ProfileErrorKeys.BirthdayInvalid;
        public const string ProfileErrorBirthdayFuture = ProfileErrorKeys.BirthdayFuture;
        public const string ProfileErrorAvatarUnknown = ProfileErrorKeys.AvatarUnknown;
        public const string ProfileErrorOffline = ProfileErrorKeys.Offline;
        public const string ProfileErrorRateLimited = ProfileErrorKeys.RateLimited;
        public const string ProfileErrorUnavailable = ProfileErrorKeys.Unavailable;
        public const string ProfileErrorSignedOut = ProfileErrorKeys.SignedOut;
        public const string ProfileErrorNewerSchema = ProfileErrorKeys.NewerSchema;
        public const string ProfileErrorBusy = ProfileErrorKeys.Busy;
        public const string ProfileErrorNotConfigured = ProfileErrorKeys.NotConfigured;
        public const string ProfileErrorUnknown = ProfileErrorKeys.Unknown;

        // HowToPlay table.
        public const string HowToGoal = "howto.goal";
        public const string HowToTips = "howto.tips";
        public const string HowToKeyboardHeader = "howto.keyboard.header";
        public const string HowToKeyboardControls = "howto.keyboard.controls";
        public const string HowToGamepadHeader = "howto.gamepad.header";
        public const string HowToGamepadControls = "howto.gamepad.controls";
    }
}
