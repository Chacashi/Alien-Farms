using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class LobbyChatRulesTests
    {
        [TestCase(false, false, true, ChatRejectReason.Closed)]
        [TestCase(true, false, true, ChatRejectReason.NotSeated)]
        [TestCase(true, true, true, ChatRejectReason.Banned)]
        [TestCase(true, true, false, ChatRejectReason.Empty)]
        public void Evaluate_UsesFixedRejectionPriority(bool open, bool seated, bool banned, ChatRejectReason expected)
        {
            Assert.That(LobbyChatRules.Evaluate(open, seated, banned, ChatLineKind.Text, 0, 4, true, false),
                Is.EqualTo(expected));
        }

        [TestCase(-1, false, ChatRejectReason.InvalidPhrase)]
        [TestCase(4, false, ChatRejectReason.InvalidPhrase)]
        [TestCase(0, false, ChatRejectReason.TooFast)]
        [TestCase(3, true, ChatRejectReason.None)]
        public void Evaluate_ValidatesPhraseIdBeforeRate(int id, bool rateOk, ChatRejectReason expected)
        {
            Assert.That(LobbyChatRules.Evaluate(true, true, false, ChatLineKind.Phrase, id, 4, true, rateOk),
                Is.EqualTo(expected));
        }
    }
}
