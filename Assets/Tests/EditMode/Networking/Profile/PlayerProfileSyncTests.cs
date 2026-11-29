using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Networking.Profile;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AlienFarms.Networking.Tests.Profile
{
    public sealed class PlayerProfileSyncTests
    {
        private OnlineSessionChannel _session;
        private PlayerProfileChannel _profile;
        private PlayerProfileSettings _settings;
        private PlayerProfileSync _sync;
        private FakeStore _store;
        private FakeNames _names;
        private FakeLegacy _legacy;
        private List<float> _delays;
        private int _republished;
        private Task _mirrorDelay;

        [SetUp]
        public void SetUp()
        {
            _session = ScriptableObject.CreateInstance<OnlineSessionChannel>();
            _profile = ScriptableObject.CreateInstance<PlayerProfileChannel>();
            _settings = ScriptableObject.CreateInstance<PlayerProfileSettings>();
            _store = new FakeStore();
            _names = new FakeNames();
            _legacy = new FakeLegacy();
            _delays = new List<float>();
            _republished = 0;
            _mirrorDelay = null;
            _sync = new PlayerProfileSync(_store, _names, _legacy, _session, _profile, _settings,
                id => id == "alien" || id == "cow", "alien", () => _republished++,
                () => new DateTime(2026, 11, 28), (seconds, _) =>
                {
                    _delays.Add(seconds);
                    return _mirrorDelay ?? Task.CompletedTask;
                });
            _sync.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _sync.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_profile);
            Object.DestroyImmediate(_session);
        }

        [Test]
        public void MissingProfile_SkipSavesLegacySuggestionAndMirrorsName()
        {
            _store.QueueLoad(ProfileStoreResult.Loaded(ProfileReadResult.Missing, default, null));
            _store.Saves.Enqueue(ProfileStoreResult.Saved("saved"));
            SignIn("first");

            Assert.That(_profile.NeedsFirstRun, Is.True);
            Assert.That(_profile.SuggestedNickname, Is.EqualTo("Ana María"));
            Assert.That(_session.DisplayName, Is.Empty);
            Assert.That(_profile.RequestSkipFirstRun("cow"), Is.True);

            Assert.That(_profile.SaveState, Is.EqualTo(ProfileSaveState.Saved));
            Assert.That(_profile.HasCloudProfile, Is.True);
            Assert.That(_profile.NeedsFirstRun, Is.False);
            Assert.That(_profile.LastInfoKey, Is.EqualTo(ProfileErrorKeys.Saved));
            Assert.That(_store.Locks, Is.EqualTo(new string[] { null }));
            Assert.That(_store.Written[0].Profile.Nickname, Is.EqualTo("Ana María"));
            Assert.That(_session.DisplayName, Is.EqualTo("Ana María"));
            Assert.That(_session.AvatarId, Is.EqualTo("cow"));
            Assert.That(_names.Updated, Is.EqualTo("Ana_María"));
            Assert.That(_legacy.Clears, Is.EqualTo(1));
            Assert.That(_republished, Is.EqualTo(1));
        }

        [Test]
        public void MissingProfile_FailedSkipStaysDismissedAfterAccountSwitch()
        {
            _store.QueueLoad(ProfileStoreResult.Loaded(ProfileReadResult.Missing, default, null));
            _store.Saves.Enqueue(ProfileStoreResult.Failed());
            SignIn("first");
            Assert.That(_profile.NeedsFirstRun, Is.True);

            Assert.That(_profile.RequestSkipFirstRun(), Is.True);
            Assert.That(_profile.SaveState, Is.EqualTo(ProfileSaveState.Failed));
            Assert.That(_profile.NeedsFirstRun, Is.False);

            _store.QueueLoad(ProfileStoreResult.Loaded(ProfileReadResult.Missing, default, null));
            _session.SetLocalPlayerId("second");
            Assert.That(_profile.NeedsFirstRun, Is.True);
            _store.QueueLoad(ProfileStoreResult.Loaded(ProfileReadResult.Missing, default, null));
            _session.SetLocalPlayerId("first");
            Assert.That(_profile.NeedsFirstRun, Is.False);
        }

        [Test]
        public void SaveWithMatchingUgsBase_DoesNotRename()
        {
            _store.QueueLoad(Loaded("Brave Pilot", "original"));
            _store.Saves.Enqueue(ProfileStoreResult.Saved("saved"));
            _names.PlayerName = "Brave_Pilot#1234";
            SignIn("first");

            Assert.That(_profile.RequestSave(_profile.Profile.WithStatus("Ready")), Is.True);
            Assert.That(_profile.SaveState, Is.EqualTo(ProfileSaveState.Saved));
            Assert.That(_names.Updated, Is.Null);
            Assert.That(_republished, Is.Zero);
        }

        [Test]
        public async Task PendingUgsRename_AllowsEditingAndTimesOut()
        {
            var pending = new TaskCompletionSource<string>();
            var timeout = new TaskCompletionSource<bool>();
            _names.Pending = pending.Task;
            _mirrorDelay = timeout.Task;
            _store.QueueLoad(Loaded("Current", "original"));
            _store.Saves.Enqueue(ProfileStoreResult.Saved("first"));
            _store.Saves.Enqueue(ProfileStoreResult.Saved("second"));
            SignIn("first");

            Assert.That(_profile.RequestSave(_profile.Profile.WithNickname("First Draft")), Is.True);
            Assert.That(_names.Updated, Is.EqualTo("First_Draft"));
            Assert.That(_profile.IsEditable, Is.True);
            Assert.That(_profile.RequestSave(_profile.Profile.WithNickname("Next Draft")), Is.True);
            Assert.That(_profile.SaveState, Is.EqualTo(ProfileSaveState.Saved));
            Assert.That(_session.DisplayName, Is.EqualTo("Next Draft"));
            Assert.That(_names.Updated, Is.EqualTo("First_Draft"));

            Assert.That(_delays, Is.EqualTo(new[] { 10f }));
            LogAssert.Expect(LogType.Warning, "[PlayerProfileSync] Updating the UGS player name timed out.");
            _names.Pending = null;
            timeout.SetResult(true);
            await Task.Yield();

            Assert.That(_names.Updated, Is.EqualTo("Next_Draft"));
            Assert.That(_republished, Is.EqualTo(1));
            pending.SetResult("First_Draft#1234");
            await Task.Yield();
            Assert.That(_republished, Is.EqualTo(1));
        }

        [Test]
        public void MissingProfile_WhenPlayerNameThrows_LeavesLoading()
        {
            _names.ThrowOnRead = true;
            _store.QueueLoad(ProfileStoreResult.Loaded(ProfileReadResult.Missing, default, null));
            LogAssert.Expect(LogType.Exception,
                "InvalidOperationException: [PlayerProfileSync] Unexpected profile load failure (InvalidOperationException).");

            SignIn("first");

            Assert.That(_profile.LoadState, Is.EqualTo(ProfileLoadState.Failed));
            Assert.That(_profile.LastErrorKey, Is.EqualTo(ProfileErrorKeys.Unknown));
        }

        [Test]
        public void LoadRetry_HonorsRetryAfterAndStopsAfterThreeAttempts()
        {
            _store.QueueLoad(ProfileStoreResult.Retryable(CloudSaveFailure.RateLimited, 5));
            _store.QueueLoad(ProfileStoreResult.Retryable(CloudSaveFailure.Offline));
            _store.QueueLoad(ProfileStoreResult.Retryable(CloudSaveFailure.Offline));
            SignIn("first");

            Assert.That(_delays, Is.EqualTo(new[] { 5f, 12f }));
            Assert.That(_profile.LoadState, Is.EqualTo(ProfileLoadState.Failed));
            Assert.That(_profile.LastErrorKey, Is.EqualTo(ProfileErrorKeys.Offline));
            Assert.That(_profile.NeedsFirstRun, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Conflict_ReloadsAndRetriesExactlyOnce(bool secondConflict)
        {
            _store.QueueLoad(ProfileStoreResult.Loaded(ProfileReadResult.Corrupt, default, "corrupt"));
            _store.QueueLoad(Loaded("Remote", "fresh"));
            _store.Saves.Enqueue(ProfileStoreResult.Conflict());
            _store.Saves.Enqueue(secondConflict ? ProfileStoreResult.Conflict() : ProfileStoreResult.Saved("saved"));
            SignIn("first");
            Assert.That(_profile.IsEditable, Is.True);
            Assert.That(_profile.NeedsFirstRun, Is.False);
            Assert.That(_profile.RequestSave(_profile.Profile.WithNickname("Draft")), Is.True);

            Assert.That(_store.Locks, Is.EqualTo(new[] { "corrupt", "fresh" }));
            Assert.That(_store.Written[0].Profile, Is.EqualTo(_store.Written[1].Profile));
            Assert.That(_profile.SaveState, Is.EqualTo(secondConflict ? ProfileSaveState.Failed : ProfileSaveState.Saved));
            Assert.That(_legacy.Clears, Is.EqualTo(secondConflict ? 0 : 1));
        }

        [Test]
        public void ConflictWithNewerSchema_DoesNotOverwrite()
        {
            _store.QueueLoad(Loaded("Current", "original"));
            _store.QueueLoad(ProfileStoreResult.Loaded(ProfileReadResult.NewerSchema, default, "future"));
            _store.Saves.Enqueue(ProfileStoreResult.Conflict());
            SignIn("first");
            Assert.That(_profile.RequestSave(_profile.Profile.WithNickname("Draft")), Is.True);

            Assert.That(_store.Locks, Is.EqualTo(new[] { "original" }));
            Assert.That(_profile.LoadState, Is.EqualTo(ProfileLoadState.ReadOnly));
            Assert.That(_profile.LastErrorKey, Is.EqualTo(ProfileErrorKeys.NewerSchema));
            Assert.That(_names.Updated, Is.Null);
        }

        [Test]
        public async Task AccountChange_DropsPreviousLoadAfterAwait()
        {
            var previous = new TaskCompletionSource<ProfileStoreResult>();
            _store.Loads.Enqueue(previous.Task);
            _store.QueueLoad(Loaded("Current", "fresh"));
            SignIn("first");
            Assert.That(_profile.LoadState, Is.EqualTo(ProfileLoadState.Loading));

            _session.SetLocalPlayerId("second");
            Assert.That(_profile.OwnerId, Is.EqualTo("second"));
            previous.SetResult(Loaded("Previous", "stale"));
            await Task.Yield();

            Assert.That(_profile.Profile.Nickname, Is.EqualTo("Current"));
            Assert.That(_session.DisplayName, Is.EqualTo("Current"));
        }

        [Test]
        public async Task Dispose_DropsPreviousLoadAfterAwait()
        {
            var previous = new TaskCompletionSource<ProfileStoreResult>();
            _store.Loads.Enqueue(previous.Task);
            SignIn("first");

            _sync.Dispose();
            previous.SetResult(Loaded("Previous", "stale"));
            await Task.Yield();

            Assert.That(_profile.LoadState, Is.EqualTo(ProfileLoadState.Unavailable));
            Assert.That(_session.DisplayName, Is.Empty);
            Assert.That(_session.AvatarId, Is.Empty);
        }

        [Test]
        public async Task AccountChange_DropsPreviousSaveAfterAwait()
        {
            var previous = new TaskCompletionSource<ProfileStoreResult>();
            _store.PendingSave = previous.Task;
            _store.QueueLoad(Loaded("Previous", "old"));
            _store.QueueLoad(Loaded("Current", "fresh"));
            SignIn("first");
            _profile.RequestSave(_profile.Profile.WithNickname("Draft"));
            Assert.That(_profile.SaveState, Is.EqualTo(ProfileSaveState.Saving));

            _session.SetLocalPlayerId("second");
            previous.SetResult(ProfileStoreResult.Saved("stale"));
            await Task.Yield();

            Assert.That(_profile.Profile.Nickname, Is.EqualTo("Current"));
            Assert.That(_session.DisplayName, Is.EqualTo("Current"));
            Assert.That(_legacy.Clears, Is.Zero);
            Assert.That(_names.Updated, Is.Null);
        }

        [Test]
        public void SaveWhileJoining_DoesNotWrite()
        {
            _store.QueueLoad(Loaded("Current", "fresh"));
            SignIn("first");
            _session.TrySetStatus(OnlineSessionStatus.Joining);
            _profile.RequestSave(_profile.Profile.WithNickname("Draft"));

            Assert.That(_store.Written, Is.Empty);
            Assert.That(_profile.LastErrorKey, Is.EqualTo(ProfileErrorKeys.SignedOut));
        }

        private void SignIn(string owner)
        {
            _session.TrySetStatus(OnlineSessionStatus.SigningIn);
            _session.SetLocalPlayerId(owner);
            _session.TrySetStatus(OnlineSessionStatus.Ready);
        }

        private static ProfileStoreResult Loaded(string name, string writeLock)
        {
            var profile = new PlayerProfileData(name, "", "", "alien", default);
            return ProfileStoreResult.Loaded(ProfileReadResult.Ok, new PlayerProfileRecord(1, profile, 0), writeLock);
        }

        private sealed class FakeStore : IPlayerProfileStore
        {
            public Queue<Task<ProfileStoreResult>> Loads { get; } = new Queue<Task<ProfileStoreResult>>();
            public Task<ProfileStoreResult> PendingSave { get; set; }
            public Queue<ProfileStoreResult> Saves { get; } = new Queue<ProfileStoreResult>();
            public List<string> Locks { get; } = new List<string>();
            public List<PlayerProfileRecord> Written { get; } = new List<PlayerProfileRecord>();

            public void QueueLoad(ProfileStoreResult result) => Loads.Enqueue(Task.FromResult(result));
            public Task<ProfileStoreResult> LoadOwnAsync() => Loads.Dequeue();

            public Task<ProfileStoreResult> SaveOwnAsync(PlayerProfileRecord record, string writeLock)
            {
                Locks.Add(writeLock);
                Written.Add(record);
                return PendingSave ?? Task.FromResult(Saves.Dequeue());
            }
        }

        private sealed class FakeNames : IPlayerNameGateway
        {
            private string _playerName = "Brave#1234";

            public bool ThrowOnRead { get; set; }
            public string PlayerName
            {
                get => ThrowOnRead ? throw new InvalidOperationException("Private player name") : _playerName;
                set => _playerName = value;
            }
            public Task<string> Pending { get; set; }
            public string Updated { get; private set; }

            public Task<string> UpdatePlayerNameAsync(string name)
            {
                Updated = name;
                if (Pending != null)
                {
                    return Pending;
                }

                PlayerName = name + "#1234";
                return Task.FromResult(PlayerName);
            }
        }

        private sealed class FakeLegacy : ILegacyNameSource
        {
            public int Clears { get; private set; }
            public string Read() => "Ana María";
            public void Clear() => Clears++;
        }
    }
}
