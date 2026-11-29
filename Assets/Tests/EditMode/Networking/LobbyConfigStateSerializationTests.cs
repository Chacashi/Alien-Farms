using AlienFarms.Networking.Session;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;

namespace AlienFarms.Networking.Tests
{
    public sealed class LobbyConfigStateSerializationTests
    {
        [TestCase(0, 0, 0)]
        [TestCase(0, 0, 1)]
        [TestCase(255, 254, 65535)]
        public void RoundTrip_UsesFourBytesAndPreservesEveryField(int map, int mode, int revision)
        {
            var state = new LobbyConfigState((byte)map, (byte)mode, (ushort)revision);
            using (var writer = new FastBufferWriter(4, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(state);
                byte[] bytes = writer.ToArray();
                Assert.That(bytes.Length, Is.EqualTo(4));

                using (var reader = new FastBufferReader(bytes, Allocator.Temp))
                {
                    reader.ReadNetworkSerializable(out LobbyConfigState actual);
                    Assert.That(reader.Position, Is.EqualTo(bytes.Length));
                    Assert.That(actual.Map, Is.EqualTo(map));
                    Assert.That(actual.Mode, Is.EqualTo(mode));
                    Assert.That(actual.Revision, Is.EqualTo(revision));
                    Assert.That(actual, Is.EqualTo(state));
                }
            }
        }
    }
}
