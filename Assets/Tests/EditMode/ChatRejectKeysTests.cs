using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ChatRejectKeysTests
    {
        [TestCase(ChatRejectReason.None, null)]
        [TestCase(ChatRejectReason.Empty, null)]
        [TestCase(ChatRejectReason.TooFast, "chat.error.too_fast")]
        [TestCase(ChatRejectReason.NotSeated, "chat.error.unavailable")]
        [TestCase(ChatRejectReason.Closed, "chat.error.unavailable")]
        [TestCase(ChatRejectReason.Banned, "chat.error.unavailable")]
        [TestCase(ChatRejectReason.InvalidPhrase, "chat.error.unavailable")]
        public void ToKey_MapsRejections(ChatRejectReason reason, string expected)
        {
            Assert.That(ChatRejectKeys.ToKey(reason), Is.EqualTo(expected));
        }
    }
}
