using System.Text;
using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ChatTextRulesTests
    {
        [TestCase("<b>x</b>", "bx/b")]
        [TestCase("<size=200>", "size=200")]
        [TestCase("<color>", "color")]
        [TestCase("  a\n  b\r\nc  ", "a b c")]
        [TestCase("a\u0001\u200B\u202Eb", "ab")]
        [TestCase(" \n  ", "")]
        [TestCase(null, "")]
        public void Clean_SanitizesAndCollapsesSpaces(string raw, string expected)
        {
            Assert.That(ChatTextRules.Clean(raw), Is.EqualTo(expected));
            Assert.That(ChatTextRules.IsSendable(raw), Is.EqualTo(expected.Length > 0));
        }

        [TestCase(120)]
        [TestCase(121)]
        public void Clean_CapsAsciiAt120(int length)
        {
            Assert.That(ChatTextRules.Clean(new string('x', length)), Is.EqualTo(new string('x', 120)));
        }

        [Test]
        public void Clean_CapsAccentsByUtf8Bytes()
        {
            string result = ChatTextRules.Clean(new string('é', 120));
            Assert.That(result, Is.EqualTo(new string('é', 62)));
            Assert.That(Encoding.UTF8.GetByteCount(result), Is.LessThanOrEqualTo(125));
        }

        [Test]
        public void Clean_RemovesSupplementaryCharactersBeforeApplyingLimits()
        {
            const string emoji = "\U0001F642";
            string charBoundary = new string('x', 119);
            string byteBoundary = new string('é', 61);

            Assert.That(ChatTextRules.Clean(charBoundary + emoji + "x"), Is.EqualTo(charBoundary + "x"));
            Assert.That(ChatTextRules.Clean(byteBoundary + emoji + "xyz"), Is.EqualTo(byteBoundary + "xyz"));
            Assert.That(ChatTextRules.Clean("a" + emoji + "b"), Is.EqualTo("ab"));
        }

        [Test]
        public void Clean_RemovesUnpairedSurrogates()
        {
            Assert.That(ChatTextRules.Clean("a\uD800b"), Is.EqualTo("ab"));
            Assert.That(ChatTextRules.Clean("a\uDC00"), Is.EqualTo("a"));
        }

        [Test]
        public void CutToUtf8_CutsPlainlyWithoutKeepingDiscriminator()
        {
            Assert.That(DisplayNameSanitizer.CutToUtf8("Captain#1234", 7), Is.EqualTo("Captain"));
            Assert.That(DisplayNameSanitizer.CutToUtf8("a\U0001F642", 4), Is.EqualTo("a"));
            Assert.That(DisplayNameSanitizer.CutToUtf8("a ", 2), Is.EqualTo("a "));
            Assert.That(DisplayNameSanitizer.CutToUtf8(null, 4), Is.Empty);
            Assert.That(DisplayNameSanitizer.CutToUtf8("x", 0), Is.Empty);
        }
    }
}
