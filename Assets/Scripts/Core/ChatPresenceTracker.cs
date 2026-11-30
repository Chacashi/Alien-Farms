using System;

namespace AlienFarms.Core
{
    public sealed class ChatPresenceTracker
    {
        private const int MaxSeats = 2;

        private OnlineLobbySeat _first;
        private OnlineLobbySeat _second;
        private bool _firstKicked;
        private bool _secondKicked;

        public void Prime(ReadOnlySpan<OnlineLobbySeat> seats, int count)
        {
            ValidateCount(seats, count);
            _first = FindSeat(seats, count, PlayerId.Player1);
            _second = FindSeat(seats, count, PlayerId.Player2);
            _firstKicked = false;
            _secondKicked = false;
        }

        public int Update(ReadOnlySpan<OnlineLobbySeat> seats, int count, Span<ChatPresenceChange> output)
            => Update(seats, count, output, false);

        public int Update(ReadOnlySpan<OnlineLobbySeat> seats, int count, Span<ChatPresenceChange> output, bool readyReset)
        {
            ValidateCount(seats, count);
            OnlineLobbySeat first = FindSeat(seats, count, PlayerId.Player1);
            OnlineLobbySeat second = FindSeat(seats, count, PlayerId.Player2);
            bool firstReplaced = IsReplacement(_first, first);
            bool secondReplaced = IsReplacement(_second, second);
            ChatPresenceChange? firstChange = Compare(_first, first, _firstKicked, readyReset, firstReplaced);
            ChatPresenceChange? secondChange = Compare(_second, second, _secondKicked, readyReset, secondReplaced);
            int changeCount = (firstChange.HasValue ? 1 : 0) + (secondChange.HasValue ? 1 : 0)
                + (firstReplaced ? 1 : 0) + (secondReplaced ? 1 : 0);
            if (output.Length < changeCount)
            {
                throw new ArgumentException("Output is too short for the presence changes.", nameof(output));
            }

            int written = 0;
            WriteChanges(output, ref written, _first, firstChange, firstReplaced);
            WriteChanges(output, ref written, _second, secondChange, secondReplaced);

            _first = first;
            _second = second;
            _firstKicked &= first.Id != PlayerId.None && !firstReplaced;
            _secondKicked &= second.Id != PlayerId.None && !secondReplaced;
            return written;
        }

        public void MarkKicked(PlayerId seat)
        {
            _firstKicked |= seat == PlayerId.Player1 && _first.Id == seat;
            _secondKicked |= seat == PlayerId.Player2 && _second.Id == seat;
        }

        private static bool IsReplacement(in OnlineLobbySeat previous, in OnlineLobbySeat current) =>
            previous.Id != PlayerId.None && current.Id != PlayerId.None
            && !string.IsNullOrEmpty(previous.UgsPlayerId) && !string.IsNullOrEmpty(current.UgsPlayerId)
            && !string.Equals(previous.UgsPlayerId, current.UgsPlayerId, StringComparison.Ordinal);

        private static void WriteChanges(Span<ChatPresenceChange> output, ref int written,
            in OnlineLobbySeat previous, ChatPresenceChange? change, bool replaced)
        {
            if (replaced)
            {
                output[written++] = new ChatPresenceChange(ChatLineKind.Left, previous);
            }

            if (change.HasValue)
            {
                output[written++] = change.Value;
            }
        }

        private static ChatPresenceChange? Compare(in OnlineLobbySeat previous, in OnlineLobbySeat current,
            bool kicked, bool readyReset, bool replaced)
        {
            if (current.Id == PlayerId.None)
            {
                return previous.Id == PlayerId.None || kicked ? null : new ChatPresenceChange(ChatLineKind.Left, previous);
            }

            if (previous.Id == PlayerId.None || replaced)
            {
                return new ChatPresenceChange(ChatLineKind.Joined, current);
            }

            return !readyReset && !previous.IsReady && current.IsReady
                ? new ChatPresenceChange(ChatLineKind.Ready, current)
                : null;
        }

        private static OnlineLobbySeat FindSeat(ReadOnlySpan<OnlineLobbySeat> seats, int count, PlayerId id)
        {
            for (int i = 0; i < count; i++)
            {
                if (seats[i].Id == id)
                {
                    return seats[i];
                }
            }

            return default;
        }

        private static void ValidateCount(ReadOnlySpan<OnlineLobbySeat> seats, int count)
        {
            if ((uint)count > MaxSeats || count > seats.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
        }
    }
}
