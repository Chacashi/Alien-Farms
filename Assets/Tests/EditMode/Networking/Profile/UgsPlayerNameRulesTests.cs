using AlienFarms.Networking.Profile;
using NUnit.Framework;

namespace AlienFarms.Networking.Tests.Profile
{
    public sealed class UgsPlayerNameRulesTests
    {
        [Test]
        public void ConvertsWhitespaceAndRemovesHashForUgs()
        {
            Assert.That(UgsPlayerNameRules.FromNickname(" Ána María#12 "), Is.EqualTo("Ána_María12"));
            Assert.That(UgsPlayerNameRules.BaseOf("Ana_María#1234"), Is.EqualTo("Ana_María"));
            Assert.That(UgsPlayerNameRules.BaseOf(null), Is.Empty);
        }
    }
}
