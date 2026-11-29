using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ProfileNameSuggestionTests
    {
        [Test]
        public void UsesConfiguredMinimumAndPrefix()
        {
            var limits = new ProfileLimits(8, 120, 40, 1900);
            Assert.That(ProfileNameSuggestion.Suggest("Zorg", "Brave#1234", "idabcd", "ET", limits),
                Is.EqualTo("ET123400"));
        }

        [TestCase(" <Zorg> ", "Brave#1234", "idabcd", "Zorg")]
        [TestCase("", "Brave#1234", "idabcd", "Brave")]
        [TestCase("", "QA_Zorg#68333", "idabcd", "QA Zorg")]
        [TestCase("", "ExceptionalDenyingLightbulb#12345", "idabcd", "Alien12345")]
        [TestCase("", "", "idabcd", "Alienabcd")]
        public void ChoosesFirstUsableSuggestion(string legacy, string ugs, string id, string expected)
        {
            Assert.That(ProfileNameSuggestion.Suggest(legacy, ugs, id, "Alien", new ProfileLimits(3, 120, 40, 1900)), Is.EqualTo(expected));
        }
    }
}
