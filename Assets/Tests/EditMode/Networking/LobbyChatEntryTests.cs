using AlienFarms.Core;
using AlienFarms.Networking.Session;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;

namespace AlienFarms.Networking.Tests
{
    public sealed class LobbyChatEntryTests
    {
        [Test]
        public void RoundTrip_PreservesMaximumUtf8Fields()
        {
            string text = new string('\u00e9', 62) + "!";
            string name = new string('N', 29);
            string ugsId = new string('U', 61);
            var entry = new LobbyChatEntry(uint.MaxValue, ChatLineKind.Text, PlayerId.Player2, byte.MaxValue,
                4_000_000_000L, new FixedString64Bytes(ugsId), new FixedString32Bytes(name),
                new FixedString128Bytes(text));

            using var writer = new FastBufferWriter(256, Allocator.Temp);
            writer.WriteNetworkSerializable(entry);
            Assert.That(writer.Length, Is.EqualTo(242));
            using var reader = new FastBufferReader(writer.ToArray(), Allocator.Temp);
            reader.ReadNetworkSerializable(out LobbyChatEntry result);
            Assert.That(reader.Position, Is.EqualTo(writer.Length));

            Assert.That(result.Equals(entry), Is.True);
            Assert.That(result.GetHashCode(), Is.EqualTo(entry.GetHashCode()));
            ChatLine line = result.ToChatLine(ugsId);
            Assert.That(line.Sequence, Is.EqualTo(uint.MaxValue));
            Assert.That(line.Kind, Is.EqualTo(ChatLineKind.Text));
            Assert.That(line.Seat, Is.EqualTo(PlayerId.Player2));
            Assert.That(line.Arg, Is.EqualTo(byte.MaxValue));
            Assert.That(line.UnixSeconds, Is.EqualTo(4_000_000_000L));
            Assert.That(line.SenderName, Is.EqualTo(name));
            Assert.That(line.SenderUgsId, Is.EqualTo(ugsId));
            Assert.That(line.Text, Is.EqualTo(text));
            Assert.That(line.IsLocal, Is.True);
            Assert.That(result.ToChatLine("other", PlayerId.Player2).IsLocal, Is.False);
        }

        [Test]
        public void Equals_UsesSequenceAndPayload()
        {
            var text = new FixedString128Bytes("hello");
            var entry = new LobbyChatEntry(1, ChatLineKind.Text, PlayerId.Player1, 0, 42, default, default, text);
            var next = new LobbyChatEntry(2, ChatLineKind.Text, PlayerId.Player1, 0, 42, default, default, text);
            var differentText = new LobbyChatEntry(1, ChatLineKind.Text, PlayerId.Player1, 0, 42,
                default, default, new FixedString128Bytes("bye"));

            Assert.That(entry.Equals(next), Is.False);
            Assert.That(entry.Equals(differentText), Is.False);
            Assert.That(entry.ToChatLine(null, PlayerId.Player1).IsLocal, Is.True);
        }
    }
}
