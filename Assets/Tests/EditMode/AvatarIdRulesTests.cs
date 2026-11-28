using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class AvatarIdRulesTests
    {
        [TestCase(" A-LiEn_02 ", "alien_02")]
        [TestCase("abcdefghijklmnopQR", "abcdefghijklmnop")]
        [TestCase(null, "")]
        [TestCase("<>!", "")]
        public void NormalizesUntrustedIds(string raw, string expected)
        {
            Assert.That(AvatarIdRules.Normalize(raw), Is.EqualTo(expected));
        }
    }
}
