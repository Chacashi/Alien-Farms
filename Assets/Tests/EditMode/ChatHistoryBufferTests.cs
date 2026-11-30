using System;
using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ChatHistoryBufferTests
    {
        [TestCase(1)]
        [TestCase(3)]
        public void Add_WrapsAtCapacityAndEnumeratesOldestFirst(int capacity)
        {
            var history = new ChatHistoryBuffer<int>(capacity);
            for (int i = 0; i < capacity * 3; i++)
            {
                history.Add(i);
            }

            Assert.That(history.Count, Is.EqualTo(capacity));
            for (int i = 0; i < capacity; i++)
            {
                Assert.That(history[i], Is.EqualTo(capacity * 2 + i));
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = history[capacity]);
            history.Clear();
            Assert.That(history.Count, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = history[0]);
            history.Add(42);
            Assert.That(history[0], Is.EqualTo(42));
        }
    }
}
