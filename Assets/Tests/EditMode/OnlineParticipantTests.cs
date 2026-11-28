using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class OnlineParticipantTests
    {
        [Test]
        public void EqualityIncludesAvatarAndSupportsLegacyConstructor()
        {
            var legacy = new OnlineParticipant("id", "Zorg", true, true);
            var empty = new OnlineParticipant("id", "Zorg", true, true, "");
            var alien = new OnlineParticipant("id", "Zorg", true, true, "alien");
            var cow = new OnlineParticipant("id", "Zorg", true, true, "cow");
            Assert.That(legacy, Is.EqualTo(empty));
            Assert.That(legacy.GetHashCode(), Is.EqualTo(empty.GetHashCode()));
            Assert.That(alien, Is.Not.EqualTo(cow));
        }
    }
}
