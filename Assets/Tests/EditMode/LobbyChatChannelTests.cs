using System.Reflection;
using AlienFarms.Core;
using AlienFarms.Data;
using NUnit.Framework;
using UnityEngine;

namespace AlienFarms.Tests
{
    public sealed class LobbyChatChannelTests
    {
        private LobbyChatChannel _channel;

        [SetUp]
        public void SetUp() => _channel = ScriptableObject.CreateInstance<LobbyChatChannel>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_channel);

        [Test]
        public void Append_KeepsNewestLinesAndClearResetsHistoryAndReject()
        {
            int changes = 0;
            _channel.Changed += () => changes++;
            _channel.SetAvailable(true);
            for (uint sequence = 1; sequence <= LobbyChatChannel.MaxLines + 1; sequence++)
            {
                _channel.Append(Line(sequence));
            }

            Assert.That(_channel.Count, Is.EqualTo(LobbyChatChannel.MaxLines));
            Assert.That(_channel.GetLine(0).Sequence, Is.EqualTo(2u));
            Assert.That(_channel.GetLine(_channel.Count - 1).Sequence, Is.EqualTo(21u));
            _channel.SetReject(ChatRejectKeys.TooFast);
            _channel.Clear();
            Assert.That(_channel.Count, Is.Zero);
            Assert.That(_channel.LastRejectKey, Is.Null);
            Assert.That(_channel.IsAvailable, Is.True);
            Assert.That(_channel.Revision, Is.EqualTo(LobbyChatChannel.MaxLines + 4));
            Assert.That(changes, Is.EqualTo(_channel.Revision));
        }

        [Test]
        public void ResetStatics_HidesPreviousStateAndRestartsRevisionOnWrite()
        {
            _channel.Append(Line(1));
            _channel.SetAvailable(true);
            _channel.SetReject(ChatRejectKeys.TooFast);
            MethodInfo reset = typeof(LobbyChatChannel).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(reset, Is.Not.Null);
            reset.Invoke(null, null);

            Assert.That(_channel.Count, Is.Zero);
            Assert.That(_channel.Revision, Is.Zero);
            Assert.That(_channel.IsAvailable, Is.False);
            Assert.That(_channel.LastRejectKey, Is.Null);
            _channel.Append(Line(2));
            Assert.That(_channel.Count, Is.EqualTo(1));
            Assert.That(_channel.Revision, Is.EqualTo(1));
            Assert.That(_channel.GetLine(0).Sequence, Is.EqualTo(2u));
        }

        [Test]
        public void RequestSend_RejectsEmptyOrUnheardRequestsAndPassesCleanText()
        {
            Assert.That(_channel.RequestSend("hello"), Is.False);
            string received = null;
            _channel.SendRequested += clean => received = clean;

            Assert.That(_channel.RequestSend("  <>\n"), Is.False);
            Assert.That(received, Is.Null);
            Assert.That(_channel.RequestSend(" hello   world "), Is.True);
            Assert.That(received, Is.EqualTo("hello world"));
        }

        [Test]
        public void RequestPhrase_RequiresListenerAndByteId()
        {
            Assert.That(_channel.RequestPhrase(0), Is.False);
            int received = -1;
            _channel.PhraseRequested += id => received = id;

            Assert.That(_channel.RequestPhrase(-1), Is.False);
            Assert.That(_channel.RequestPhrase(256), Is.False);
            Assert.That(_channel.RequestPhrase(0), Is.True);
            Assert.That(received, Is.Zero);
        }

        private static ChatLine Line(uint sequence)
            => new ChatLine(sequence, ChatLineKind.Text, PlayerId.Player1, 0, "Host", "id", "Hi", 0, true);
    }
}
