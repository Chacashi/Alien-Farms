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
            ChatPresenceChange? firstChange = Compare(_first, first, _firstKicked, readyReset);
            ChatPresenceChange? secondChange = Compare(_second, second, _secondKicked, readyReset);
            int changeCount = (firstChange.HasValue ? 1 : 0) + (secondChange.HasValue ? 1 : 0);
            if (output.Length < changeCount)
            {
                throw new ArgumentException("Output is too short for the presence changes.", nameof(output));
            }

            int written = 0;
            if (firstChange.HasValue)
            {
                output[written++] = firstChange.Value;
            }

            if (secondChange.HasValue)
            {
                output[written++] = secondChange.Value;
            }

            _first = first;
            _second = second;
            _firstKicked &= first.Id != PlayerId.None;
            _secondKicked &= second.Id != PlayerId.None;
            return written;
        }

        public void MarkKicked(PlayerId seat)
        {
            _firstKicked |= seat == PlayerId.Player1 && _first.Id == seat;
            _secondKicked |= seat == PlayerId.Player2 && _second.Id == seat;
        }

        private static ChatPresenceChange? Compare(in OnlineLobbySeat previous, in OnlineLobbySeat current,
            bool kicked, bool readyReset)
        {
            if (current.Id == PlayerId.None)
            {
                return previous.Id == PlayerId.None || kicked ? null : new ChatPresenceChange(ChatLineKind.Left, previous);
            }

            if (previous.Id == PlayerId.None)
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
