using System;
using Unity.Netcode;

namespace AlienFarms.Networking.Session
{
    public struct LobbyConfigState : INetworkSerializable, IEquatable<LobbyConfigState>
    {
        public LobbyConfigState(byte map, byte mode, ushort revision)
        {
            Map = map;
            Mode = mode;
            Revision = revision;
        }

        public byte Map;
        public byte Mode;
        public ushort Revision;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Map);
            serializer.SerializeValue(ref Mode);
            serializer.SerializeValue(ref Revision);
        }

        public bool Equals(LobbyConfigState other)
        {
            return Map == other.Map && Mode == other.Mode && Revision == other.Revision;
        }

        public override bool Equals(object obj) => obj is LobbyConfigState other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Map, Mode, Revision);
    }
}
