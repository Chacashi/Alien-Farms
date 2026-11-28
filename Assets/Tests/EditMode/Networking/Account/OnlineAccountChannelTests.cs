using AlienFarms.Core;
using AlienFarms.Data;
using NUnit.Framework;
using UnityEngine;

namespace AlienFarms.Networking.Tests.Account
{
    public sealed class OnlineAccountChannelTests
    {
        private OnlineAccountChannel _channel;

        [SetUp]
        public void SetUp() => _channel = ScriptableObject.CreateInstance<OnlineAccountChannel>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_channel);

        [Test]
        public void RequestsWithoutListenersAreRejected()
        {
            Assert.That(_channel.RequestGoogleSignIn(), Is.False);
            Assert.That(_channel.LastErrorKey, Is.EqualTo(AccountErrorKeys.NotConfigured));
            Assert.That(_channel.RequestSignOut(), Is.False);
            _channel.SetStatus(AccountStatus.AwaitingBrowser);
            Assert.That(_channel.RequestCancel(), Is.False);
        }

        [Test]
        public void AcceptedRequestsClearFeedbackBeforeDispatch()
        {
            int signIns = 0;
            int signOuts = 0;
            _channel.GoogleSignInRequested += () =>
            {
                Assert.That(_channel.LastErrorKey, Is.Null);
                Assert.That(_channel.LastInfoKey, Is.Null);
                signIns++;
            };
            _channel.SignOutRequested += () => signOuts++;
            _channel.SetError(AccountErrorKeys.Busy);
            _channel.SetInfo(AccountErrorKeys.Linked);

            Assert.That(_channel.RequestGoogleSignIn(), Is.True);
            Assert.That(_channel.RequestSignOut(), Is.True);
            Assert.That(signIns, Is.EqualTo(1));
            Assert.That(signOuts, Is.EqualTo(1));
        }

        [TestCase(AccountStatus.Unavailable, false)]
        [TestCase(AccountStatus.Idle, false)]
        [TestCase(AccountStatus.Checking, false)]
        [TestCase(AccountStatus.AwaitingBrowser, true)]
        [TestCase(AccountStatus.Linking, false)]
        [TestCase(AccountStatus.Switching, false)]
        [TestCase(AccountStatus.SigningOut, false)]
        public void CancelOnlyDispatchesWhileAwaitingBrowser(AccountStatus status, bool expected)
        {
            int dispatches = 0;
            _channel.CancelRequested += () => dispatches++;
            _channel.SetStatus(status);

            Assert.That(_channel.RequestCancel(), Is.EqualTo(expected));
            Assert.That(dispatches, Is.EqualTo(expected ? 1 : 0));
        }
    }
}
