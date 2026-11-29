using AlienFarms.Core;
using AlienFarms.Data;
using NUnit.Framework;
using UnityEngine;

namespace AlienFarms.Tests
{
    public sealed class LobbyBrowserChannelTests
    {
        private LobbyBrowserChannel _channel;

        [SetUp]
        public void SetUp() => _channel = ScriptableObject.CreateInstance<LobbyBrowserChannel>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_channel);

        [Test]
        public void Results_AreCopiedAndFailureClearsThem()
        {
            Assert.That(_channel.Status, Is.EqualTo(LobbyBrowserStatus.Idle));
            Assert.That(_channel.MapFilter, Is.EqualTo(LobbyBrowserChannel.AnyFilter));
            Assert.That(_channel.ModeFilter, Is.EqualTo(LobbyBrowserChannel.AnyFilter));
            _channel.SetBrowsing(true);
            _channel.SetThrottle(4.5);
            _channel.SetLoading();
            Assert.That(_channel.Status, Is.EqualTo(LobbyBrowserStatus.Loading));

            var listings = new[] { new OnlineLobbyListing("id", "Room", "Host", -1, 0, 1, 2, false) };
            _channel.SetResults(listings, 1, true);
            listings[0] = default;
            Assert.That(_channel.Status, Is.EqualTo(LobbyBrowserStatus.Loaded));
            Assert.That(_channel.ListingCount, Is.EqualTo(1));
            Assert.That(_channel.GetListing(0).IsJoinable, Is.True);
            Assert.That(_channel.PageIndex, Is.EqualTo(1));
            Assert.That(_channel.HasNextPage, Is.True);

            _channel.SetFailed("offline");
            Assert.That(_channel.Status, Is.EqualTo(LobbyBrowserStatus.Failed));
            Assert.That(_channel.LastErrorKey, Is.EqualTo("offline"));
            Assert.That(_channel.ListingCount, Is.Zero);
            Assert.That(_channel.HasNextPage, Is.False);
            Assert.That(_channel.NextManualAt, Is.EqualTo(4.5));
            Assert.That(_channel.IsBrowsing, Is.True);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _channel.GetListing(0));
        }

        [Test]
        public void Requests_PublishPageAndFiltersBeforeRefresh()
        {
            Assert.That(_channel.RequestRefresh(), Is.False);
            Assert.That(_channel.RequestPage(1), Is.False);
            int requests = 0;
            (int, int, int) query = default;
            _channel.RefreshRequested += () =>
            {
                requests++;
                query = (_channel.PageIndex, _channel.MapFilter, _channel.ModeFilter);
            };

            Assert.That(_channel.RequestPage(1), Is.True);
            Assert.That(query, Is.EqualTo((1, -1, -1)));
            Assert.That(_channel.RequestPage(-1), Is.False);
            _channel.SetFilters(1, 2);
            _channel.SetFilters(1, 2);
            Assert.That(query, Is.EqualTo((0, 1, 2)));
            Assert.That(requests, Is.EqualTo(2));
        }

        [Test]
        public void RequestRefresh_CanQueueBeforeBrowsingReopens()
        {
            int requests = 0;
            _channel.RefreshRequested += () => requests++;

            Assert.That(_channel.IsBrowsing, Is.False);
            Assert.That(_channel.RequestRefresh(), Is.True);
            Assert.That(requests, Is.EqualTo(1));
        }

        [TestCase(1, false, true)]
        [TestCase(2, false, false)]
        [TestCase(1, true, false)]
        public void ListingJoinability_RequiresAnOpenSeatAndNoKick(int players, bool kicked, bool expected)
        {
            var listing = new OnlineLobbyListing("id", "Room", "Host", 0, 0, players, 2, kicked);
            Assert.That(listing.IsJoinable, Is.EqualTo(expected));
        }
    }
}
