using AlienFarms.Core;
using AlienFarms.UI;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class LobbyBrowserRulesTests
    {
        [TestCase(0, true, false, -1, false)]
        [TestCase(0, true, false, 1, true)]
        [TestCase(1, false, false, -1, true)]
        [TestCase(1, false, false, 1, false)]
        [TestCase(1, true, true, 1, false)]
        [TestCase(1, true, false, 0, false)]
        public void PaginatorChecksBoundsAndLoading(int page, bool next, bool loading, int step, bool expected)
        {
            Assert.That(LobbyBrowserRules.CanPage(page, next, loading, step), Is.EqualTo(expected));
        }

        [TestCase(8.01, 3)]
        [TestCase(9, 2)]
        [TestCase(10.99, 1)]
        [TestCase(11, 0)]
        [TestCase(12, 0)]
        public void RefreshCountdownRoundsUpUntilDeadline(double now, int expected)
        {
            Assert.That(LobbyBrowserRules.RefreshSeconds(11, now), Is.EqualTo(expected));
        }

        [TestCase(false, 1, true, null)]
        [TestCase(false, 2, false, null)]
        [TestCase(true, 1, false, LocalizationKeys.OnlineBrowseKicked)]
        public void RowShowsKickedAndSkipsNonJoinableListings(bool kicked, int players, bool joinable, string key)
        {
            var listing = new OnlineLobbyListing("id", "Room", "Host", -1, -1, players, 2, kicked);
            Assert.That(listing.IsJoinable, Is.EqualTo(joinable));
            Assert.That(LobbyBrowserRules.RowStatusKey(listing), Is.EqualTo(key));
        }
    }
}
