using AlienFarms.Networking.Session;
using NUnit.Framework;
using Unity.Services.Multiplayer;

namespace AlienFarms.Networking.Tests
{
    public sealed class SessionListingRulesTests
    {
        [Test]
        public void CreationPropertiesUsePublicQueryIndices()
        {
            var properties = SessionListingRules.BuildProperties(6, "farm", "classic", "Farmer");
            Assert.That(properties.Count, Is.EqualTo(5));
            AssertProperty("proto", "6", PropertyIndex.String1);
            AssertProperty("map", "farm", PropertyIndex.String2);
            AssertProperty("mode", "classic", PropertyIndex.String3);
            AssertProperty("state", "open", PropertyIndex.String4);
            AssertProperty("host", "Farmer", PropertyIndex.None);

            void AssertProperty(string key, string value, PropertyIndex index)
            {
                SessionProperty property = properties[key];
                Assert.That(property.Value, Is.EqualTo(value));
                Assert.That(property.Visibility, Is.EqualTo(VisibilityPropertyOptions.Public));
                Assert.That(property.Index, Is.EqualTo(index));
            }
        }

        [Test]
        public void UpdatingListingRetainsTheStateIndex()
        {
            var properties = SessionListingRules.BuildMutableProperties("junkyard", "blitz", SessionListingKeys.Playing);
            Assert.That(properties.Count, Is.EqualTo(3));
            Assert.That(properties["map"].Value, Is.EqualTo("junkyard"));
            Assert.That(properties["mode"].Value, Is.EqualTo("blitz"));
            Assert.That(properties["state"].Value, Is.EqualTo("playing"));
            Assert.That(properties["state"].Index, Is.EqualTo(PropertyIndex.String4));
        }

        [Test]
        public void NameRemovesRichTextDelimitersAndUnicodeFormatCharacters()
        {
            Assert.That(SessionListingRules.SanitizeName("<b>Fa\u200Brm\u202E\U000E0001</b>", "?"),
                Is.EqualTo("bFarm/b"));
            Assert.That(SessionListingRules.SanitizeName("<\u200B\u202E>", "?"), Is.EqualTo("?"));
        }

        [Test]
        public void NameUsesFallbackAndPreservesWholeSurrogatePairs()
        {
            Assert.That(SessionListingRules.SanitizeName(" \r\n<> ", " Farmer "), Is.EqualTo("Farmer"));
            string prefix = new string('a', 31);
            Assert.That(SessionListingRules.SanitizeName(prefix + "\U0001F33E", null), Is.EqualTo(prefix));
            Assert.That(SessionListingRules.SanitizeName("Farm \U0001F33E", null), Is.EqualTo("Farm \U0001F33E"));
        }
    }
}
