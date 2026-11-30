using System;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "LobbyChatChannel", menuName = "Alien Farms/Networking/Lobby Chat Channel (Runtime)")]
    public sealed class LobbyChatChannel : ScriptableObject
    {
        public const int MaxLines = 20;

        private static int _currentGeneration;

        [NonSerialized] private ChatHistoryBuffer<ChatLine> _history = new ChatHistoryBuffer<ChatLine>(MaxLines);
        [NonSerialized] private int _generation = -1;
        [NonSerialized] private int _revision;
        [NonSerialized] private bool _isAvailable;
        [NonSerialized] private string _lastRejectKey;

        public event Action Changed;
        public event Action<string> SendRequested;
        public event Action<int> PhraseRequested;

        public int Count => IsCurrent ? _history.Count : 0;
        public int Revision => IsCurrent ? _revision : 0;
        public bool IsAvailable => IsCurrent && _isAvailable;
        public string LastRejectKey => IsCurrent ? _lastRejectKey : null;

        private bool IsCurrent => _generation == _currentGeneration;

        public ChatLine GetLine(int index)
        {
            if ((uint)index >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _history[index];
        }

        public bool RequestSend(string raw)
        {
            Action<string> request = SendRequested;
            if (request == null)
            {
                return false;
            }

            string clean = ChatTextRules.Clean(raw);
            if (clean.Length == 0)
            {
                return false;
            }

            ClearReject();
            request.Invoke(clean);
            return true;
        }

        public bool RequestPhrase(int id)
        {
            Action<int> request = PhraseRequested;
            if (request == null || (uint)id > byte.MaxValue)
            {
                return false;
            }

            ClearReject();
            request.Invoke(id);
            return true;
        }

        public void Append(in ChatLine line)
        {
            EnsureCurrent();
            _history.Add(line);
            NotifyChanged();
        }

        public void SetCapacity(int capacity)
        {
            if (capacity <= 0 || capacity > MaxLines)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            EnsureCurrent();
            if (_history.Capacity == capacity)
            {
                return;
            }

            var history = new ChatHistoryBuffer<ChatLine>(capacity);
            int first = Math.Max(0, _history.Count - capacity);
            for (int i = first; i < _history.Count; i++)
            {
                history.Add(_history[i]);
            }

            _history = history;
            if (first > 0)
            {
                NotifyChanged();
            }
        }

        public void Clear()
        {
            EnsureCurrent();
            if (_history.Count == 0 && _lastRejectKey == null)
            {
                return;
            }

            _history.Clear();
            _lastRejectKey = null;
            NotifyChanged();
        }

        public void SetAvailable(bool available)
        {
            EnsureCurrent();
            if (_isAvailable != available)
            {
                _isAvailable = available;
                NotifyChanged();
            }
        }

        public void SetReject(string key)
        {
            EnsureCurrent();
            if (!string.Equals(_lastRejectKey, key, StringComparison.Ordinal))
            {
                _lastRejectKey = key;
                NotifyChanged();
            }
        }

        public void ClearReject() => SetReject(null);

        private void OnEnable() => hideFlags |= HideFlags.DontUnloadUnusedAsset;

        private void NotifyChanged()
        {
            _revision++;
            Changed?.Invoke();
        }

        private void EnsureCurrent()
        {
            if (IsCurrent)
            {
                return;
            }

            _generation = _currentGeneration;
            _history.Clear();
            _revision = 0;
            _isAvailable = false;
            _lastRejectKey = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _currentGeneration++;
    }
}
