using System;
using System.Collections.Generic;
using AlienFarms.Core;
using AlienFarms.Data;
using UnityEngine;
using UnityEngine.Localization;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class ChatTextCatalog : MonoBehaviour
    {
        [SerializeField] private ChatSettings _settings;
        [SerializeField] private LobbyConfigCatalog _catalog;

        private readonly Dictionary<string, LocalizedStringBinding> _bindings = new(StringComparer.Ordinal);

        public event Action Changed;

        private void Awake()
        {
            Add(LocalizationKeys.ChatSystemJoined);
            Add(LocalizationKeys.ChatSystemLeft);
            Add(LocalizationKeys.ChatSystemReady);
            Add(LocalizationKeys.ChatSystemMapChanged);
            Add(LocalizationKeys.ChatSystemModeChanged);
            Add(LocalizationKeys.ChatSystemKicked);
            Add(ChatRejectKeys.TooFast);
            Add(ChatRejectKeys.Unavailable);

            for (int i = 0; _settings != null && i < _settings.PhraseCount; i++)
            {
                Add(_settings.GetPhraseKey(i));
            }

            for (int i = 0; _catalog != null && i < _catalog.MapCount; i++)
            {
                Add(_catalog.GetMap(i)?.NameKey);
            }

            for (int i = 0; _catalog != null && i < _catalog.ModeCount; i++)
            {
                Add(_catalog.GetMode(i)?.NameKey);
            }
        }

        private void OnEnable()
        {
            foreach (LocalizedStringBinding binding in _bindings.Values)
            {
                binding.Enable();
            }
        }

        private void OnDisable()
        {
            foreach (LocalizedStringBinding binding in _bindings.Values)
            {
                binding.Disable();
            }
        }

        public string Get(string key) =>
            key != null && _bindings.TryGetValue(key, out LocalizedStringBinding binding) ? binding.Value : null;

        private void Add(string key)
        {
            if (!string.IsNullOrEmpty(key) && !_bindings.ContainsKey(key))
            {
                _bindings.Add(key, new LocalizedStringBinding(new LocalizedString(LocalizationKeys.UiTable, key), NotifyChanged));
            }
        }

        private void NotifyChanged() => Changed?.Invoke();

        private void OnValidate()
        {
            if (_settings == null || _catalog == null)
            {
                Debug.LogWarning($"[{nameof(ChatTextCatalog)}] Assign chat settings and the lobby config catalog.", this);
            }
        }
    }
}

