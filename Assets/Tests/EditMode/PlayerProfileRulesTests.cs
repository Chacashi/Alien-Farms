using System;
using System.Text;
using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class PlayerProfileRulesTests
    {
        [Test]
        public void NicknameAndDetailsFitTheirBudgets()
        {
            string nickname = PlayerProfileRules.SanitizeNickname("  <Á é>12345678901234 ");
            Assert.That(nickname.Length, Is.EqualTo(14));
            Assert.That(nickname, Does.StartWith("Á é"));
            Assert.That(Encoding.UTF8.GetByteCount(nickname), Is.LessThanOrEqualTo(29));
            Assert.That(PlayerProfileRules.SanitizeText(" <a>\r\nb\0c ", 4), Is.EqualTo("a bc"));
        }

        [TestCase(1899, ProfileErrorKeys.BirthdayInvalid)]
        [TestCase(2027, ProfileErrorKeys.BirthdayFuture)]
        public void ValidateDistinguishesInvalidAndFutureBirthdays(int year, string expected)
        {
            Assert.That(ProfileBirthday.TryCreate(year, 1, 1, DateTime.MaxValue, 1, out ProfileBirthday birthday), Is.True);
            var data = new PlayerProfileData("Ana", "", "", "alien", birthday);
            var limits = new ProfileLimits(3, 120, 40, 1900);
            Assert.That(PlayerProfileRules.Validate(data, limits, new DateTime(2026, 1, 1), id => id == "alien"),
                Is.EqualTo(expected));
        }

        [TestCase("ab", "alien", ProfileErrorKeys.NicknameShort)]
        [TestCase("<>", "alien", ProfileErrorKeys.NicknameInvalid)]
        [TestCase("Ana", "unknown", ProfileErrorKeys.AvatarUnknown)]
        [TestCase("Ana", "ALIEN", null)]
        public void ValidateUsesSanitizedValues(string name, string avatar, string expected)
        {
            var data = new PlayerProfileData(name, "", "", avatar, default);
            var limits = new ProfileLimits(3, 120, 40, 1900);
            Assert.That(PlayerProfileRules.Validate(data, limits, new DateTime(2026, 1, 1), id => id == "alien"),
                Is.EqualTo(expected));
        }
    }
}
