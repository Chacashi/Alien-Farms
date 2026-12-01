using System;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Input;
using AlienFarms.UI;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.Menu
{
    /// <summary>
    /// Online phase of the MainMenu (hub, join, room) for the title owner. Talks to the network only through the
    /// <see cref="OnlineSessionChannel"/> and <see cref="OnlineLobbyChannel"/>: buttons call their <c>Request*</c> methods
    /// and every channel change only marks the panel dirty. The panel is rebuilt from the channels in the next frame's
    /// Update (never inside a button click), so the owner's input scope changes outside the event system and nothing is
    /// redrawn per frame. A full rebuild also covers a MainMenu reloaded while in a session (R1).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OnlineMenuController : MonoBehaviour
    {
        private const int NoHover = -1;

        [Header("Config")]
        [SerializeField, Tooltip("Runtime online session channel (OnlineSessionChannel.asset).")]
        private OnlineSessionChannel _session;

        [SerializeField, Tooltip("Runtime online lobby channel (OnlineLobbyChannel.asset).")]
        private OnlineLobbyChannel _lobby;

        [SerializeField, Tooltip("Selectable characters; lobby character indices are roster indices.")]
        private CharacterRoster _roster;

        [SerializeField, Tooltip("Optional: runtime progress channel (PlayerProgressChannel.asset). A 'host left' error becomes 'host left: win recorded' when a win was recorded for it.")]
        private PlayerProgressChannel _progress;

        [SerializeField, Tooltip("Runtime channel for the local player's profile.")] private PlayerProfileChannel _profile;
        [SerializeField, Tooltip("Avatar catalog for the hub and room seats.")] private AvatarCatalog _avatars;

        [Header("References")]
        [SerializeField, Tooltip("Controller for the first-run and edit profile panels.")] private ProfileMenuController _profileMenu;
        [SerializeField, Tooltip("Online panel view (UI_OnlinePanel).")]
        private OnlinePanelView _view;

        private PlayerMenuInput _owner;
        private GameObject _focusOverride;
        private OnlineScreen _shownScreen;
        private int _dirtyFrame;
        private int _hoverIndex = NoHover;
        private bool _isActive;
        private OnlineHubIntent _intent;
        private OnlineHubIntent _joinReturn;
        private bool _resetCreateForm;
        private ProfileScreenMode _requestedProfile;
        private bool _returnToTitleAfterProfile;
        private bool _dirty;
        private bool _focusPending;
        private bool _chatFocusDeferred;
        private bool _hasShownScreen;
        private bool _shownReadOnly;
        private bool _shownLocked;
        private bool _shownCanStart;
        private bool _shownRejoin;
        private int _shownRejoinSeconds = -1;
        // The host-left win notice was consumed for the 'host left' error on screen: keep showing it until that error goes.
        private bool _hostLeftWinShown;

        /// <summary>The player backed out of the hub (Back / Cancel): the menu flow returns to the title.</summary>
        public event Action ExitRequested;

        /// <summary>True while the online panel is entered.</summary>
        public bool IsActive => _isActive;

        /// <summary>True while the host is loading the match (lobby Starting): the scene is loaded by the network.</summary>
        public bool IsLoadingMatch => _isActive
            && _session != null && _session.Status == OnlineSessionStatus.InSession
            && _lobby != null && _lobby.Phase == OnlineLobbyPhase.Starting;

        private OnlineSessionStatus Status => _session != null ? _session.Status : OnlineSessionStatus.SignedOut;

        private OnlineLobbyPhase LobbyPhase => _lobby != null ? _lobby.Phase : OnlineLobbyPhase.Unavailable;

        internal bool OwnsProfile => _profile != null && _session != null
            && !string.IsNullOrEmpty(_session.LocalPlayerId) && _profile.OwnerId == _session.LocalPlayerId;

        private bool NeedsFirstRun => _profileMenu != null && OwnsProfile && _profile.NeedsFirstRun;

        private ProfileLoadState ProfileLoad => OwnsProfile ? _profile.LoadState : ProfileLoadState.Unavailable;

        private OnlineScreen CurrentScreen => OnlineMenuRules.Resolve(Status, LobbyPhase, _intent,
            _requestedProfile, NeedsFirstRun, ProfileLoad);

        public bool IsProfileCurrent => _isActive && CurrentScreen == OnlineScreen.Profile;
        internal UnityEngine.EventSystems.EventSystem ProfileEventSystem => _owner != null ? _owner.MenuEventSystem : null;

        public void RefreshProfile() => MarkDirty();

        private void OnEnable()
        {
            if (_profile != null)
            {
                _profile.Changed += MarkDirty;
            }

            if (_profileMenu != null)
            {
                _profileMenu.CloseRequested += CloseProfile;
            }

            if (_session != null)
            {
                _session.Changed += MarkDirty;
            }

            if (_lobby != null)
            {
                _lobby.Changed += MarkDirty;
            }

            if (_progress != null)
            {
                _progress.Changed += MarkDirty;
            }

            if (_view != null)
            {
                _view.CardClicked += HandleCardClicked;
                _view.CardSelected += HandleCardSelected;
                _view.CodeSubmitted += HandleCodeSubmitted;
                _view.KickRequested += Kick;
                if (_view.Browser != null)
                {
                    _view.Browser.JoinRequested += JoinById;
                    _view.Browser.Changed += MarkDirty;
                }

                if (_view.RoomConfig != null)
                {
                    _view.RoomConfig.ConfigRequested += ConfigureRoom;
                }
            }

            // Changes may have happened while disabled (or before this scene loaded): rebuild everything.
            _hasShownScreen = false;
            MarkDirty();
        }

        private void OnDisable()
        {
            if (_profile != null)
            {
                _profile.Changed -= MarkDirty;
            }

            if (_profileMenu != null)
            {
                _profileMenu.CloseRequested -= CloseProfile;
            }

            if (_session != null)
            {
                _session.Changed -= MarkDirty;
            }

            if (_lobby != null)
            {
                _lobby.Changed -= MarkDirty;
            }

            if (_progress != null)
            {
                _progress.Changed -= MarkDirty;
            }

            if (_view != null)
            {
                _view.CardClicked -= HandleCardClicked;
                _view.CardSelected -= HandleCardSelected;
                _view.CodeSubmitted -= HandleCodeSubmitted;
                _view.KickRequested -= Kick;
                if (_view.Browser != null)
                {
                    _view.Browser.JoinRequested -= JoinById;
                    _view.Browser.Changed -= MarkDirty;
                }

                if (_view.RoomConfig != null)
                {
                    _view.RoomConfig.ConfigRequested -= ConfigureRoom;
                }
            }
        }

        private void Update()
        {
            TickRejoin();

            // Strictly after the frame that marked it: changes may come from a button click inside the event system.
            bool chatEditEnded = _chatFocusDeferred && _view.Chat?.IsEditing != true;
            if (!_isActive || (_dirty ? Time.frameCount <= _dirtyFrame : !chatEditEnded))
            {
                return;
            }

            _dirty = false;
            Refresh();
        }

        /// <summary>
        /// Opens the online panel for <paramref name="owner"/> and asks to sign in. <paramref name="owner"/> may be null
        /// (MainMenu reloaded in a session before any player joined): the panel renders and focus waits for an owner.
        /// </summary>
        public void Enter(PlayerMenuInput owner)
        {
            if (!_isActive)
            {
                _isActive = true;
                _intent = OnlineHubIntent.Hub;
                _hoverIndex = NoHover;
                if (_view != null)
                {
                    _view.Show();
                }

                if (_session != null)
                {
                    _session.RequestSignIn();
                }
            }

            _owner = owner;
            _hasShownScreen = false;
            MarkDirty();
        }

        /// <summary>Closes the panel. Leaves a session in progress (unless the match is loading) and declines a rejoin offer.</summary>
        public void Exit()
        {
            if (!_isActive)
            {
                return;
            }

            if (_session != null && LobbyPhase != OnlineLobbyPhase.Starting && OnlineSessionStatusRules.CanLeave(Status))
            {
                _session.RequestLeave();
            }

            // Leaving the hub gives up the seat held after a drop: the automatic rejoin must not bring the player back.
            if (_session != null && !_returnToTitleAfterProfile)
            {
                _session.RequestDeclineRejoin();
            }

            _isActive = false;
            _requestedProfile = ProfileScreenMode.None;
            _returnToTitleAfterProfile = false;
            if (_profileMenu != null)
            {
                _profileMenu.Clear();
            }
            _owner = null;
            _dirty = false;
            _shownRejoin = false;
            _focusPending = false;
            _chatFocusDeferred = false;
            _focusOverride = null;
            if (_view != null)
            {
                _view.Hide();
            }
        }

        /// <summary>Re-applies the owner's input scope and focus on the next frame (menu flow ApplyPlayerState).</summary>
        public void RefreshFocus()
        {
            _focusPending = true;
            MarkDirty();
        }

        /// <summary>
        /// Owner's Cancel backs out of hub screens, dismisses Kick, clears Ready, releases a pick or focuses Leave.
        /// In Busy it cancels the pending operation or leaves the panel if possible.
        /// </summary>
        public bool HandleCancel()
        {
            if (!_isActive)
            {
                return false;
            }

            switch (CurrentScreen)
            {
                case OnlineScreen.Join:
                case OnlineScreen.Browse:
                case OnlineScreen.Create:
                    Back();
                    return true;
                case OnlineScreen.Room:
                    if (_view != null && _view.Chat?.ConsumeTextCancel() == true)
                    {
                        return true;
                    }

                    if (_view != null && _view.CancelKickConfirmation())
                    {
                        return true;
                    }

                    if (!IsHost && TryGetLocalSeat(out OnlineLobbySeat seat) && seat.IsReady)
                    {
                        ToggleReady();
                    }
                    else if (HasLocalCharacter())
                    {
                        _lobby.RequestCharacter(OnlineLobbyChannel.ReleaseCharacter);
                    }
                    else
                    {
                        FocusLeave();
                    }

                    return true;
                case OnlineScreen.Busy:
                    return CancelBusyInternal();
                case OnlineScreen.Profile:
                    return _profileMenu != null && _profileMenu.HandleCancel();
                default:
                    ExitRequested?.Invoke();
                    return true;
            }
        }

        // ---- Buttons (OnClick) ----

        /// <summary>Opens the profile from the online hub.</summary>
        public void OpenProfile()
        {
            if (_isActive && Status == OnlineSessionStatus.Ready && CurrentScreen == OnlineScreen.Hub)
            {
                EnterProfile(false);
            }
        }

        /// <summary>Requests the profile for the current online owner, including after title sign-in.</summary>
        public void EnterProfile(bool returnToTitle)
        {
            if (!_isActive || _profileMenu == null)
            {
                return;
            }

            _requestedProfile = ProfileScreenMode.Edit;
            _returnToTitleAfterProfile = returnToTitle;
            _intent = OnlineHubIntent.Hub;
            if (!returnToTitle && _session != null)
            {
                _session.ClearError();
            }

            MarkDirty();
        }

        private void CloseProfile()
        {
            _requestedProfile = ProfileScreenMode.None;
            if (_profileMenu != null)
            {
                _profileMenu.Clear();
            }

            if (_returnToTitleAfterProfile)
            {
                ExitRequested?.Invoke();
            }
            else
            {
                MarkDirty();
            }
        }

        // Keeps the existing prefab event functional until BTN_Create is rewired.
        public void CreateRoom() => OpenCreate();

        public void OpenBrowse() => OpenHubScreen(OnlineHubIntent.Browse);

        public void OpenCreate() => OpenHubScreen(OnlineHubIntent.Create);

        private void OpenHubScreen(OnlineHubIntent intent)
        {
            if (!_isActive || _session == null || CurrentScreen != OnlineScreen.Hub)
            {
                return;
            }

            // A stale error (e.g. host left) must not stay on screen after a new action.
            _session.ClearError();
            if (Status == OnlineSessionStatus.SignedOut)
            {
                _session.RequestSignIn();
                return;
            }

            if (Status == OnlineSessionStatus.Ready)
            {
                _intent = intent;
                _resetCreateForm = intent == OnlineHubIntent.Create;
                MarkDirty();
            }
        }

        public void ConfirmCreate()
        {
            if (_isActive && CurrentScreen == OnlineScreen.Create && _view != null && _view.CreateRoom != null)
            {
                _session?.RequestCreate(_view.CreateRoom.Options);
            }
        }

        private void JoinById(string sessionId)
        {
            if (_isActive && CurrentScreen == OnlineScreen.Browse)
            {
                _session?.RequestJoinById(sessionId);
            }
        }

        private void ConfigureRoom(int mapIndex, int modeIndex)
        {
            if (_isActive && IsHost && CurrentScreen == OnlineScreen.Room && LobbyPhase == OnlineLobbyPhase.Open)
            {
                _lobby.RequestConfig(mapIndex, modeIndex);
            }
        }

        public void ToggleReady()
        {
            if (_isActive && CurrentScreen == OnlineScreen.Room && LobbyPhase == OnlineLobbyPhase.Open
                && !IsHost && TryGetLocalSeat(out OnlineLobbySeat seat) && seat.HasCharacter)
            {
                _lobby.RequestReady(!seat.IsReady);
            }
        }

        public void Kick(PlayerId id)
        {
            if (_isActive && CurrentScreen == OnlineScreen.Room && _lobby != null
                && _lobby.TryGetSeat(id, out OnlineLobbySeat seat)
                && OnlineMenuRules.CanKick(LobbyPhase, IsHost, true, seat))
            {
                _lobby.RequestKick(id);
            }
        }

        /// <summary>
        /// Hub 'Reconnect (n s)': rejoins the session this machine dropped from (the channel checks the offer and reports
        /// <c>rejoin_expired</c> when it ran out). Signed out: retries the sign-in instead.
        /// </summary>
        public void RejoinRoom()
        {
            if (!_isActive || _session == null || CurrentScreen != OnlineScreen.Hub)
            {
                return;
            }

            _session.ClearError();
            if (Status == OnlineSessionStatus.SignedOut)
            {
                _session.RequestSignIn();
                return;
            }

            _session.RequestRejoin();
            MarkDirty();
        }

        /// <summary>Hub 'Join room': opens the code screen.</summary>
        public void OpenJoin()
        {
            OnlineScreen screen = CurrentScreen;
            if (!_isActive || (screen != OnlineScreen.Hub && screen != OnlineScreen.Browse))
            {
                return;
            }

            _joinReturn = screen == OnlineScreen.Browse ? OnlineHubIntent.Browse : OnlineHubIntent.Hub;
            _intent = OnlineHubIntent.Join;
            if (_session != null)
            {
                _session.ClearError();
            }

            MarkDirty();
        }

        /// <summary>Join screen 'Join': joins with the typed code (validated by the channel).</summary>
        public void ConfirmJoin()
        {
            if (!_isActive || _session == null || _view == null || CurrentScreen != OnlineScreen.Join)
            {
                return;
            }

            if (Status == OnlineSessionStatus.SignedOut)
            {
                _session.RequestSignIn();
                return;
            }

            _session.RequestJoin(_view.CodeText);
        }

        /// <summary>Room 'Leave'.</summary>
        public void LeaveRoom()
        {
            if (_isActive && _session != null)
            {
                if (_session.RequestLeave() && _lobby != null && _lobby.ReadyResetNotice)
                {
                    _lobby.ClearReadyResetNotice();
                }
            }
        }

        /// <summary>Room 'Start' (host): the lobby validates and loads the match.</summary>
        public void StartMatch()
        {
            if (_isActive && _session != null && _session.IsHost && _lobby != null)
            {
                _lobby.RequestStart();
            }
        }

        /// <summary>'Back' on the hub (exit to the title) or on the join screen (back to the hub).</summary>
        public void Back()
        {
            if (!_isActive)
            {
                return;
            }

            OnlineScreen screen = CurrentScreen;
            if ((screen == OnlineScreen.Join || screen == OnlineScreen.Hub || screen == OnlineScreen.Browse
                || screen == OnlineScreen.Create) && _session != null)
            {
                _session.ClearError();
            }

            if (screen == OnlineScreen.Join || screen == OnlineScreen.Browse || screen == OnlineScreen.Create)
            {
                _intent = screen == OnlineScreen.Join ? _joinReturn : OnlineHubIntent.Hub;
                MarkDirty();
            }
            else if (screen == OnlineScreen.Hub)
            {
                ExitRequested?.Invoke();
            }
        }

        /// <summary>Busy 'Cancel'.</summary>
        public void CancelBusy()
        {
            if (_isActive && CurrentScreen == OnlineScreen.Busy)
            {
                CancelBusyInternal();
            }
        }

        // ---- Internals ----

        private bool CancelBusyInternal()
        {
            OnlineSessionStatus status = Status;
            ProfileLoadState profileLoad = ProfileLoad;
            if (!OnlineMenuRules.CanCancelBusy(status, profileLoad))
            {
                return false;
            }

            if (status == OnlineSessionStatus.SigningIn || status == OnlineSessionStatus.Ready)
            {
                // Sign-in and profile loading continue in the background.
                ExitRequested?.Invoke();
            }
            else if (_session != null)
            {
                _session.RequestLeave();
            }

            if (status != OnlineSessionStatus.Joining || _intent != OnlineHubIntent.Browse)
            {
                _intent = OnlineHubIntent.Hub;
            }

            MarkDirty();
            return true;
        }

        // 1 Hz redraw of 'Reconnect (n s)' while it shows: only compares the whole second (no allocation per frame).
        private void TickRejoin()
        {
            if (!_isActive || !_shownRejoin || _session == null)
            {
                return;
            }

            double now = Time.realtimeSinceStartupAsDouble;
            double expiresAt = _session.RejoinExpiresAt;
            if (!OnlineMenuRules.ShowsRejoin(_session.HasRejoinOffer, expiresAt, now))
            {
                // Expired: a full refresh hides it and moves the focus off it.
                if (!_dirty)
                {
                    MarkDirty();
                }

                return;
            }

            int seconds = OnlineMenuRules.RejoinSecondsLeft(expiresAt, now);
            if (seconds != _shownRejoinSeconds)
            {
                _shownRejoinSeconds = seconds;
                _view.SetRejoin(true, seconds);
            }
        }

        /// <summary>Renders BTN_Rejoin on the hub; asks to move the focus off it when it just hid under the owner's cursor.</summary>
        private void RenderRejoin()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            bool hasOffer = _session != null && _session.HasRejoinOffer;
            double expiresAt = hasOffer ? _session.RejoinExpiresAt : 0d;
            bool visible = OnlineMenuRules.ShowsRejoin(hasOffer, expiresAt, now);
            int seconds = visible ? OnlineMenuRules.RejoinSecondsLeft(expiresAt, now) : 0;
            if (_shownRejoin && !visible && _owner != null && _owner.CurrentSelection == _view.RejoinSelectable)
            {
                _focusPending = true;
            }

            _shownRejoin = visible;
            _shownRejoinSeconds = seconds;
            _view.SetRejoin(visible, seconds);
        }

        private void MarkDirty()
        {
            _dirty = true;
            _dirtyFrame = Time.frameCount;
        }

        private void FocusLeave()
        {
            if (_view == null)
            {
                return;
            }

            _focusOverride = _view.LeaveSelectable;
            RefreshFocus();
        }

        // Enter / Submit inside the code input confirms the join (with a pad the field would otherwise keep the focus).
        private void HandleCodeSubmitted()
        {
            if (_isActive && CurrentScreen == OnlineScreen.Join)
            {
                ConfirmJoin();
            }
        }

        private void HandleCardClicked(CharacterDefinition character)
        {
            if (!_isActive || _lobby == null || _roster == null || CurrentScreen != OnlineScreen.Room)
            {
                return;
            }

            int index = _roster.IndexOf(character);
            if (index >= 0)
            {
                _hoverIndex = index;
                _lobby.RequestCharacter(index);
            }
        }

        private void HandleCardSelected(CharacterDefinition character)
        {
            if (!_isActive || _roster == null)
            {
                return;
            }

            int index = _roster.IndexOf(character);
            if (index != _hoverIndex)
            {
                _hoverIndex = index;
                MarkDirty();
            }
        }

        /// <summary>Rebuilds the whole panel from the channels and moves the owner's focus when the screen changed.</summary>
        private void Refresh()
        {
            if (_view == null)
            {
                return;
            }

            OnlineSessionStatus status = Status;
            OnlineLobbyPhase phase = LobbyPhase;
            if (status == OnlineSessionStatus.InSession)
            {
                // Reached the room: the next time the hub shows, it is the hub (not the code screen).
                _intent = OnlineHubIntent.Hub;
                _requestedProfile = ProfileScreenMode.None;
                _returnToTitleAfterProfile = false;
            }

            if (status == OnlineSessionStatus.Ready && _profileMenu != null && _profileMenu.ConsumeSaveSuccess())
            {
                CloseProfile();
                if (!_isActive)
                {
                    return;
                }
            }

            OnlineScreen screen = CurrentScreen;
            if (screen != OnlineScreen.Profile)
            {
                if (_profileMenu != null)
                {
                    _profileMenu.Clear();
                }
            }
            else
            {
                _intent = OnlineHubIntent.Hub;
            }

            bool screenChanged = !_hasShownScreen || screen != _shownScreen;
            _view.ShowScreen(screen);
            _view.ShowError(screen == OnlineScreen.Profile ? null : GetErrorKey(screen));
            if (screen != OnlineScreen.Hub)
            {
                // BTN_Rejoin lives in the hub: no countdown to tick elsewhere.
                _shownRejoin = false;
            }

            bool readOnly = false;
            bool locked = false;
            bool canStart = false;
            switch (screen)
            {
                case OnlineScreen.Hub:
                    RenderProfileSummary(status);
                    RenderRejoin();
                    break;
                case OnlineScreen.Profile:
                    _profileMenu.Render(NeedsFirstRun ? ProfileScreenMode.FirstRun : ProfileScreenMode.Edit);
                    break;
                case OnlineScreen.Busy:
                    _view.SetBusy(OnlineMenuRules.BusyKey(status, phase, ProfileLoad), OnlineMenuRules.CanCancelBusy(status, ProfileLoad));
                    break;
                case OnlineScreen.Browse:
                    if (_view.Browser != null)
                    {
                        _view.Browser.Render();
                    }

                    break;
                case OnlineScreen.Create:
                    if (_resetCreateForm && _view.CreateRoom != null)
                    {
                        string nickname = ProfileLoad == ProfileLoadState.Loaded
                            ? _profile.Profile.Nickname : UgsPlayerNameRules.BaseOf(_session?.LocalPlayerName);
                        _view.CreateRoom.ResetForm(nickname);
                        _resetCreateForm = false;
                    }

                    break;
                case OnlineScreen.Room:
                    readOnly = RenderRoom(phase, out locked, out canStart);
                    break;
            }

            bool roleChanged = screen == OnlineScreen.Room && (readOnly != _shownReadOnly || locked != _shownLocked);
            bool focusRequested = screenChanged || roleChanged || _focusPending;
            bool moveFocus = !focusRequested && ((screen == OnlineScreen.Room && ShouldMoveRoomFocus(canStart))
                || (screen == OnlineScreen.Browse && SelectionUnavailable())
                || (screen == OnlineScreen.Profile && ShouldMoveProfileFocus()));
            _chatFocusDeferred = !screenChanged && screen == OnlineScreen.Room
                && _view.Chat?.IsEditing == true && (focusRequested || moveFocus);
            if (_chatFocusDeferred)
            {
                _focusPending = true;
            }
            else if (focusRequested)
            {
                ApplyFocus(screen, readOnly, locked, canStart, screenChanged || roleChanged);
            }
            else if (moveFocus)
            {
                // The focused control stopped being usable: pick the default again.
                ApplyFocus(screen, readOnly, locked, canStart, true);
            }

            _shownCanStart = canStart;
        }

        /// <summary>
        /// True when the owner's focus sits on a Selectable that is no longer interactable, or when Start just became
        /// available for the host after picking a character. Only runs on channel changes (never per frame).
        /// </summary>
        private bool ShouldMoveRoomFocus(bool canStart)
        {
            GameObject selected = _owner != null ? _owner.CurrentSelection : null;
            return (canStart && !_shownCanStart && HasLocalCharacter())
                || (selected != null && (!selected.activeInHierarchy
                    || (selected.TryGetComponent(out Selectable selectable) && !selectable.IsInteractable())));
        }

        private bool SelectionUnavailable()
        {
            if (_owner == null)
            {
                return false;
            }

            GameObject selected = _owner.CurrentSelection;
            return selected == null || !selected.activeInHierarchy
                || (selected.TryGetComponent(out Selectable control) && !control.IsInteractable());
        }

        private bool ShouldMoveProfileFocus()
        {
            if (_owner == null)
            {
                return false;
            }

            GameObject selected = _owner.CurrentSelection;
            return selected == null ? _profileMenu.FirstSelected != null
                : !selected.activeInHierarchy || (selected.TryGetComponent(out Selectable control) && !control.IsInteractable());
        }

        private bool IsHost => _session != null && _session.IsHost;

        private void ApplyFocus(OnlineScreen screen, bool readOnly, bool locked, bool canStart, bool screenChanged)
        {
            if (_owner == null)
            {
                // No owner yet: keep the request until one enters.
                return;
            }

            GameObject target;
            if (_focusOverride != null && !screenChanged)
            {
                target = _focusOverride;
            }
            else if (screen == OnlineScreen.Room)
            {
                GameObject card = _view.GetFirstFreeCard();
                GameObject ready = _view.ReadySelectable;
                target = OnlineMenuRules.RoomFocusTarget(
                    readOnly, locked, card != null, ready != null, canStart, HasLocalCharacter()) switch
                {
                    OnlineRoomFocusTarget.Card => card,
                    OnlineRoomFocusTarget.Ready => ready,
                    OnlineRoomFocusTarget.Start => _view.StartSelectable,
                    _ => _view.LeaveSelectable
                };
            }
            else if (screen == OnlineScreen.Profile)
            {
                target = _profileMenu.FirstSelected;
            }
            else if (screen == OnlineScreen.Hub && _shownRejoin && _view.RejoinSelectable != null)
            {
                // Back from a drop: reconnecting is the likely next step.
                target = _view.RejoinSelectable;
            }
            else
            {
                target = _view.GetFirstSelected(screen);
            }

            _owner.EnterMenu(_view.GetRoot(screen), target);
            _hasShownScreen = true;
            _shownScreen = screen;
            _shownReadOnly = readOnly;
            _shownLocked = locked;
            _focusPending = false;
            _focusOverride = null;
        }

        /// <summary>
        /// Renders cards, seats, code, start and hint. Returns true when the room is read-only here;
        /// <paramref name="locked"/> is true while the guest is ready.
        /// </summary>
        private bool RenderRoom(OnlineLobbyPhase phase, out bool locked, out bool canStart)
        {
            PlayerId localId = _lobby != null ? _lobby.LocalPlayerId : PlayerId.None;
            OnlineLobbySeat localSeat = default;
            bool seated = _lobby != null && _lobby.TryGetSeat(localId, out localSeat);
            bool localHasCharacter = seated && localSeat.HasCharacter;
            bool open = phase == OnlineLobbyPhase.Open;

            locked = seated && localSeat.IsReady;
            bool cardsOpen = seated && open && !locked;
            int count = _roster != null ? _roster.Count : 0;
            for (int i = 0; i < count; i++)
            {
                bool hover = cardsOpen && _hoverIndex == i;
                PlayerId pickedBy = PickedBy(i, out bool ready);
                CharacterDefinition character = _roster.Get(i);
                _view.RenderCard(character, hover && localId == PlayerId.Player1, hover && localId == PlayerId.Player2,
                    pickedBy, ready);
                _view.SetCardInteractable(character, cardsOpen && (pickedBy == PlayerId.None || pickedBy == localId));
            }

            bool p1Picked = RenderSeat(PlayerId.Player1);
            bool p2Picked = RenderSeat(PlayerId.Player2);
            bool allPicked = p1Picked && p2Picked;
            _view.SetCode(_session != null ? _session.Code : null);

            bool isHost = IsHost;
            canStart = isHost && open && _lobby != null && _lobby.CanStart;
            _view.SetStart(isHost, canStart);
            int seatCount = _lobby != null ? _lobby.SeatCount : 0;
            int capacity = _session != null && _session.MaxPlayers > 0 ? _session.MaxPlayers : OnlineLobbyChannel.MaxSeats;
            bool rivalReady = false;
            for (int i = 0; i < seatCount; i++)
            {
                OnlineLobbySeat seat = _lobby.GetSeat(i);
                rivalReady |= !seat.IsHost && seat.IsReady;
            }

            _view.SetRoomInfo(_session?.RoomName, _session != null && _session.IsPublic, seatCount, capacity,
                !isHost && _lobby != null && _lobby.ReadyResetNotice);
            if (_view.RoomConfig != null)
            {
                _view.RoomConfig.Render(_lobby != null ? _lobby.Config : default, seated && open && isHost);
            }

            _view.SetReady(OnlineMenuRules.ReadyButtonVisible(phase, isHost, seated), localHasCharacter, locked);
            _view.SetHint(OnlineMenuRules.HintKey(phase, seatCount, allPicked, isHost, rivalReady, locked, capacity));
            _view.RewireRoomNavigation();

            // Not seated yet: nothing to pick, focus goes to Leave.
            return !seated;
        }

        /// <summary>Renders one seat; true when it is occupied and has a pick.</summary>
        private bool RenderSeat(PlayerId id)
        {
            OnlineLobbySeat seat = default;
            bool occupied = _lobby != null && _lobby.TryGetSeat(id, out seat);
            CharacterDefinition character = null;
            if (occupied && _roster != null)
            {
                int index = seat.HasCharacter ? seat.CharacterIndex : seat.IsLocal ? _hoverIndex : NoHover;
                character = _roster.Get(index);
            }

            OnlineParticipant participant = GetSeatParticipant(id);
            Sprite avatar = occupied && _avatars != null ? _avatars.GetSpriteOrDefault(participant.AvatarId) : null;
            _view.RenderSeat(id, seat, occupied, character, avatar, participant.UgsPlayerId,
                OnlineMenuRules.CanKick(LobbyPhase, IsHost, occupied, seat));
            return occupied && seat.HasCharacter;
        }

        private OnlineParticipant GetSeatParticipant(PlayerId seat)
        {
            int count = _session != null ? _session.ParticipantCount : 0;
            for (int i = 0; i < count; i++)
            {
                OnlineParticipant participant = _session.GetParticipant(i);
                if (OnlineSeatRules.SeatOf(participant) == seat)
                {
                    return participant;
                }
            }

            return default;
        }

        private PlayerId PickedBy(int characterIndex, out bool ready)
        {
            ready = false;
            int count = _lobby != null ? _lobby.SeatCount : 0;
            for (int i = 0; i < count; i++)
            {
                OnlineLobbySeat seat = _lobby.GetSeat(i);
                if (seat.CharacterIndex == characterIndex)
                {
                    ready = seat.IsReady || (seat.IsHost && seat.HasCharacter);
                    return seat.Id;
                }
            }

            return PlayerId.None;
        }

        private bool HasLocalCharacter() => TryGetLocalSeat(out OnlineLobbySeat seat) && seat.HasCharacter;

        private bool TryGetLocalSeat(out OnlineLobbySeat seat)
        {
            seat = default;
            return _lobby != null && _lobby.TryGetSeat(_lobby.LocalPlayerId, out seat);
        }

        private string GetErrorKey(OnlineScreen screen)
        {
            // Room refusals only belong to the room: elsewhere a stale one would hide the session error.
            string reject = screen == OnlineScreen.Room && _lobby != null ? _lobby.LastRejectKey : null;
            if (!string.IsNullOrEmpty(reject))
            {
                return reject;
            }

            string key = _session != null ? _session.LastErrorKey : null;
            if (!string.Equals(key, OnlineSessionErrorKeys.HostLeft, StringComparison.Ordinal))
            {
                _hostLeftWinShown = false;
                return key;
            }

            // The only reader of the notice: shown in place of the plain 'host left', then consumed.
            if (!_hostLeftWinShown && _progress != null && _progress.HasHostLeftWinNotice)
            {
                _hostLeftWinShown = true;
                _progress.RequestConsumeHostLeftWinNotice();
            }

            return _hostLeftWinShown ? LocalizationKeys.StatsHostLeftWin : key;
        }

        private void RenderProfileSummary(OnlineSessionStatus status)
        {
            ProfileLoadState loadState = ProfileLoad;
            string stateKey = loadState switch
            {
                ProfileLoadState.Loading => LocalizationKeys.ProfileStateLoading,
                ProfileLoadState.Loaded => NeedsFirstRun ? LocalizationKeys.ProfileStateComplete : _profile.LastInfoKey,
                ProfileLoadState.ReadOnly => LocalizationKeys.ProfileErrorNewerSchema,
                _ => LocalizationKeys.ProfileStateOffline
            };
            bool loaded = loadState == ProfileLoadState.Loaded;
            string nickname = loaded ? _profile.Profile.Nickname : UgsPlayerNameRules.BaseOf(_session?.LocalPlayerName);
            Sprite avatar = loaded && _avatars != null && !string.IsNullOrEmpty(nickname)
                ? _avatars.GetSpriteOrDefault(_profile.Profile.AvatarId)
                : null;
            _view.RenderProfileSummary(nickname, avatar, stateKey, status == OnlineSessionStatus.Ready && _profileMenu != null);
        }

        private void OnValidate()
        {
            if (_profile == null || _avatars == null || _profileMenu == null)
            {
                Debug.LogWarning($"[{nameof(OnlineMenuController)}] Missing profile channel, avatar catalog or profile menu.", this);
            }

            if (_session == null || _lobby == null)
            {
                Debug.LogWarning($"[{nameof(OnlineMenuController)}] Missing OnlineSessionChannel or OnlineLobbyChannel on '{name}'.", this);
            }

            if (_roster == null || _view == null)
            {
                Debug.LogWarning($"[{nameof(OnlineMenuController)}] Missing CharacterRoster or OnlinePanelView on '{name}'.", this);
            }
        }
    }
}
