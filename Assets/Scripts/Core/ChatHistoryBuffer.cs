using System;

namespace AlienFarms.Core
{
    public sealed class ChatHistoryBuffer<T>
    {
        private readonly T[] _items;
        private int _oldest;

        public ChatHistoryBuffer(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _items = new T[capacity];
        }

        public int Count { get; private set; }
        public int Capacity => _items.Length;

        public T this[int index] => (uint)index < (uint)Count
            ? _items[PhysicalIndex(index)]
            : throw new ArgumentOutOfRangeException(nameof(index));

        public void Add(in T item)
        {
            if (Count == _items.Length)
            {
                _items[_oldest] = item;
                _oldest = PhysicalIndex(1);
                return;
            }

            _items[PhysicalIndex(Count)] = item;
            Count++;
        }

        public void Clear()
        {
            Array.Clear(_items, 0, _items.Length);
            _oldest = 0;
            Count = 0;
        }

        private int PhysicalIndex(int index)
        {
            int remaining = _items.Length - _oldest;
            return index < remaining ? _oldest + index : index - remaining;
        }
    }
}
