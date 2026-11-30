using System;
using AlienFarms.Core;
using Unity.Collections;
using Unity.Netcode;

namespace AlienFarms.Networking.Session
{
    public struct LobbyChatEntry : INetworkSerializable, IEquatable<LobbyChatEntry>
    {
        private uint _sequence;
        private byte _kind;
        private byte _seat;
        private byte _arg;
        private long _unixSeconds;
        private FixedString64Bytes _senderUgsId;
        private FixedString32Bytes _senderName;
        private FixedString128Bytes _text;

        public LobbyChatEntry(uint sequence, ChatLineKind kind, PlayerId seat, byte arg, long unixSeconds,
            in FixedString64Bytes senderUgsId, in FixedString32Bytes senderName, in FixedString128Bytes text)
        {
            _sequence = sequence;
            _kind = (byte)kind;
            _seat = (byte)seat;
            _arg = arg;
            _unixSeconds = unixSeconds;
            _senderUgsId = senderUgsId;
            _senderName = senderName;
            _text = text;
        }

        public ChatLine ToChatLine(string localUgsId, PlayerId localSeat = PlayerId.None)
        {
            string senderUgsId = _senderUgsId.ToString();
            var seat = (PlayerId)_seat;
            var kind = (ChatLineKind)_kind;
            bool isLocal = senderUgsId.Length != 0
                ? string.Equals(senderUgsId, localUgsId, StringComparison.Ordinal)
                : kind <= ChatLineKind.Phrase && seat != PlayerId.None && seat == localSeat;
            return new ChatLine(_sequence, kind, seat, _arg,
                DisplayNameSanitizer.Sanitize(_senderName.ToString()), senderUgsId, _text.ToString(),
                _unixSeconds, isLocal);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref _sequence);
            serializer.SerializeValue(ref _kind);
            serializer.SerializeValue(ref _seat);
            serializer.SerializeValue(ref _arg);
            serializer.SerializeValue(ref _unixSeconds);
            serializer.SerializeValue(ref _senderUgsId);
            serializer.SerializeValue(ref _senderName);
            serializer.SerializeValue(ref _text);
        }

        public bool Equals(LobbyChatEntry other) =>
            _sequence == other._sequence
            && _kind == other._kind
            && _seat == other._seat
            && _arg == other._arg
            && _unixSeconds == other._unixSeconds
            && _senderUgsId.Equals(other._senderUgsId)
            && _senderName.Equals(other._senderName)
            && _text.Equals(other._text);

        public override bool Equals(object obj) => obj is LobbyChatEntry other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(_sequence, _kind, _seat, _arg, _unixSeconds, _senderUgsId, _senderName, _text);
    }
}
