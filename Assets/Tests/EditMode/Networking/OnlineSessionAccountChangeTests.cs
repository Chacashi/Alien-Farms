using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Networking.Account;
using AlienFarms.Networking.Session;
using NUnit.Framework;
using Unity.Services.Authentication;
using UnityEditor;
using UnityEngine;

namespace AlienFarms.Networking.Tests
{
    public sealed class OnlineSessionAccountChangeTests
    {
        private GameObject _root;
        private OnlineSessionService _service;
        private OnlineSessionChannel _channel;
        private NetworkSettings _settings;
        private RelaySessionConnection _connection;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject(nameof(OnlineSessionAccountChangeTests));
            _channel = ScriptableObject.CreateInstance<OnlineSessionChannel>();
            _settings = ScriptableObject.CreateInstance<NetworkSettings>();

            // Adding bare components invokes their Inspector validation before the fixture can wire them.
            bool loggingEnabled = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            try
            {
                _connection = _root.AddComponent<RelaySessionConnection>();
                _service = _root.AddComponent<OnlineSessionService>();
                using var connectionProperties = new SerializedObject(_connection);
                connectionProperties.FindProperty("_settings").objectReferenceValue = _settings;
                connectionProperties.ApplyModifiedPropertiesWithoutUndo();
                using var serviceProperties = new SerializedObject(_service);
                serviceProperties.FindProperty("_settings").objectReferenceValue = _settings;
                serviceProperties.FindProperty("_channel").objectReferenceValue = _channel;
                serviceProperties.FindProperty("_connection").objectReferenceValue = _connection;
                serviceProperties.ApplyModifiedPropertiesWithoutUndo();
                UseAuthentication(isSignedIn: false);
            }
            finally
            {
                Debug.unityLogger.logEnabled = loggingEnabled;
            }
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_channel);
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void TryBeginAccountChange_RequiresReadyAndRejectsSecondChange()
        {
            Assert.That(_service.TryBeginAccountChange(), Is.False);
            SetReady();

            Assert.That(_service.TryBeginAccountChange(), Is.True);
            Assert.That(_service.IsChangingAccount, Is.True);
            Assert.That(_service.TryBeginAccountChange(), Is.False);
        }

        [Test]
        public void TryBeginAccountChange_RejectsRejoinOffer()
        {
            SetReady();
            _channel.SetRejoinOffer("ABC123", Time.realtimeSinceStartupAsDouble + 60d);

            Assert.That(_service.TryBeginAccountChange(), Is.False);
            Assert.That(_service.IsChangingAccount, Is.False);
        }

        [Test]
        public void SignedOutDuringAccountChangeRestartsSignInWithoutErrorOrLeave()
        {
            SetReady();
            Assert.That(_service.TryBeginAccountChange(), Is.True);
            var statuses = new List<OnlineSessionStatus>();
            _channel.Changed += () => statuses.Add(_channel.Status);
            var current = RelaySessionStart.Failed(null);
            SetField(_connection, "_current", current);
            try
            {
                Invoke(_service, "HandleSignedOut");

                Assert.That(statuses, Is.EqualTo(new[] { OnlineSessionStatus.SignedOut, OnlineSessionStatus.SigningIn }));
                Assert.That(_channel.LastErrorKey, Is.Null);
                Assert.That(_connection.HasSession, Is.True);
                Assert.That(_service.IsChangingAccount, Is.True);
            }
            finally
            {
                SetField(_connection, "_current", null);
            }
        }

        [Test]
        public void EndAccountChangeWithoutSignInPublishesSignedOutAndError()
        {
            SetReady();
            Assert.That(_service.TryBeginAccountChange(), Is.True);

            _service.EndAccountChange();

            Assert.That(_service.IsChangingAccount, Is.False);
            Assert.That(_channel.Status, Is.EqualTo(OnlineSessionStatus.SignedOut));
            Assert.That(_channel.LastErrorKey, Is.EqualTo(OnlineSessionErrorKeys.SignInFailed));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EndAccountChangeWhileSignedInPublishesReadyAndRefreshesName(bool republishIdentity)
        {
            UseAuthentication(isSignedIn: true);
            SetReady();
            _channel.SetLocalPlayerId("original-player");
            Assert.That(_service.TryBeginAccountChange(), Is.True);
            if (republishIdentity)
            {
                Invoke(_service, "HandleSignedOut");
            }

            _service.EndAccountChange();

            Assert.That(_service.IsChangingAccount, Is.False);
            Assert.That(_channel.Status, Is.EqualTo(OnlineSessionStatus.Ready));
            Assert.That(_channel.LastErrorKey, Is.Null);
            Assert.That(_channel.LocalPlayerId, Is.EqualTo(republishIdentity ? "signed-in-player" : "original-player"));
            Assert.That(_channel.LocalPlayerName, Is.EqualTo("AccountTester#1234"));
        }

        [Test]
        public void CancelledGoogleSignInReturnsAccountToIdleWithoutError()
        {
            UseAuthentication(isSignedIn: true);
            SetReady();
            var accountChannel = ScriptableObject.CreateInstance<OnlineAccountChannel>();
            var googleSettings = ScriptableObject.CreateInstance<GoogleAuthSettings>();
            var secret = ScriptableObject.CreateInstance<GoogleOAuthClientSecret>();
            OnlineAccountService account;
            bool loggingEnabled = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            try
            {
                account = _root.AddComponent<OnlineAccountService>();
            }
            finally
            {
                Debug.unityLogger.logEnabled = loggingEnabled;
            }

            try
            {
                SetField(secret, "_value", "test");
                SetField(googleSettings, "_clientSecret", secret);
                SetField(googleSettings, "_clientId", "test.apps.googleusercontent.com");
                SetField(account, "_settings", googleSettings);
                SetField(account, "_channel", accountChannel);
                SetField(account, "_sessionChannel", _channel);
                SetField(account, "_sessionService", _service);
                SetField(account, "_provider", new CancelledTokenProvider());
                accountChannel.SetStatus(AccountStatus.Idle);

                Invoke(account, "HandleGoogleSignIn");

                Assert.That(accountChannel.Status, Is.EqualTo(AccountStatus.Idle));
                Assert.That(accountChannel.LastErrorKey, Is.Null);
                Assert.That(_service.IsChangingAccount, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(account);
                Object.DestroyImmediate(secret);
                Object.DestroyImmediate(googleSettings);
                Object.DestroyImmediate(accountChannel);
            }
        }

        private void UseAuthentication(bool isSignedIn)
        {
            var auth = DispatchProxy.Create<IAuthenticationService, FakeAuthentication>();
            ((FakeAuthentication)(object)auth).IsSignedIn = isSignedIn;
            SetField(_service, "_bootstrapper", new UgsBootstrapper(auth));
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private static void Invoke(object target, string name) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        public class FakeAuthentication : DispatchProxy
        {
            public bool IsSignedIn { get; set; }

            protected override object Invoke(MethodInfo method, object[] args) => method.Name switch
            {
                "get_IsSignedIn" => IsSignedIn,
                "get_PlayerId" => "signed-in-player",
                "get_PlayerName" => "AccountTester#1234",
                _ when method.IsSpecialName && (method.Name.StartsWith("add_") || method.Name.StartsWith("remove_")) => null,
                _ => throw new System.NotSupportedException(method.Name)
            };
        }

        private sealed class CancelledTokenProvider : IGoogleIdTokenProvider
        {
            public bool IsSupported => true;
            public Task<GoogleIdTokenResult> RequestIdTokenAsync(CancellationToken cancellationToken) =>
                Task.FromResult(new GoogleIdTokenResult(GoogleIdTokenOutcome.Cancelled));
            public void Dispose() { }
        }

        private void SetReady()
        {
            Assert.That(_channel.TrySetStatus(OnlineSessionStatus.SigningIn), Is.True);
            Assert.That(_channel.TrySetStatus(OnlineSessionStatus.Ready), Is.True);
        }
    }
}
