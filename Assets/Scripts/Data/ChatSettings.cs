using System;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "ChatSettings", menuName = "Alien Farms/Networking/Chat Settings")]
    public sealed class ChatSettings : ScriptableObject
    {
        private const int MaxPhrases = 8;
        private const string DefaultPhraseKey = "chat.phrase.hello";

        [SerializeField, Range(5, LobbyChatChannel.MaxLines)] private int _historySize = LobbyChatChannel.MaxLines;
        [SerializeField, Min(1)] private int _burst = 3;
        [SerializeField, Range(0.2f, 5f)] private float _refillSeconds = 1.5f;
        [SerializeField, Range(0f, 2f)] private float _minIntervalSeconds = 0.4f;
        [SerializeField, Range(0f, 10f)] private float _readyLineCooldown = 3f;
        [SerializeField] private string[] _phraseKeys =
        {
            "chat.phrase.ready", "chat.phrase.wait", "chat.phrase.gg", DefaultPhraseKey
        };
        [SerializeField] private Color _systemColor = Color.white;
        [SerializeField] private Color[] _seatColors =
        {
            new Color(0.651f, 0.886f, 0.18f),
            new Color(0.651f, 0.886f, 0.18f)
        };

        public int HistorySize => Mathf.Clamp(_historySize, 5, LobbyChatChannel.MaxLines);
        public ChatRateLimits Limits => new ChatRateLimits(Mathf.Max(1, _burst),
            Mathf.Clamp(_refillSeconds, 0.2f, 5f), Mathf.Clamp(_minIntervalSeconds, 0f, 2f));
        public float ReadyLineCooldown => Mathf.Clamp(_readyLineCooldown, 0f, 10f);
        public int PhraseCount => Mathf.Min(_phraseKeys?.Length ?? 0, MaxPhrases);
        public Color SystemColor => _systemColor;

        public string GetPhraseKey(int index) => (uint)index < (uint)PhraseCount
            ? _phraseKeys[index]
            : throw new ArgumentOutOfRangeException(nameof(index));

        public Color GetSeatColor(PlayerId seat)
        {
            int index = (int)seat - 1;
            return (uint)index < 2 && _seatColors != null && index < _seatColors.Length
                ? _seatColors[index]
                : _systemColor;
        }

        private void OnValidate()
        {
            if (_phraseKeys != null)
            {
                if (_phraseKeys.Length > MaxPhrases)
                {
                    Array.Resize(ref _phraseKeys, MaxPhrases);
                }

                for (int i = 0; i < _phraseKeys.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(_phraseKeys[i]))
                    {
                        _phraseKeys[i] = DefaultPhraseKey;
                    }
                }
            }

            int previousColorCount = _seatColors?.Length ?? 0;
            if (previousColorCount != 2)
            {
                Array.Resize(ref _seatColors, 2);
                for (int i = previousColorCount; i < _seatColors.Length; i++)
                {
                    _seatColors[i] = _systemColor;
                }
            }
        }
    }
}
