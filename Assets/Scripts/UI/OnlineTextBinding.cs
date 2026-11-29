using System;
using TMPro;
using UnityEngine.Localization;

namespace AlienFarms.UI
{
    // Dynamic entries stay subscribed so they also update when the locale changes.
    internal sealed class OnlineTextBinding
    {
        private readonly LocalizedString _entry;
        private readonly LocalizedStringBinding _binding;
        private readonly Action<string> _render;
        private string _key;

        public OnlineTextBinding(string initialKey, Action<string> render)
        {
            _key = initialKey;
            _entry = new LocalizedString(LocalizationKeys.UiTable, initialKey ?? LocalizationKeys.OnlineBrowseFilterAny);
            _render = render;
            _binding = new LocalizedStringBinding(_entry, Refresh);
        }

        public OnlineTextBinding(string initialKey, TMP_Text label)
            : this(initialKey, value =>
            {
                if (label != null)
                {
                    label.SetText(value ?? string.Empty);
                }
            })
        {
        }

        public void Enable() => _binding.Enable();
        public void Disable() => _binding.Disable();

        public void SetKey(string key)
        {
            if (_key == key)
            {
                return;
            }

            _key = key;
            if (!string.IsNullOrEmpty(key))
            {
                if (_entry.TableEntryReference.Key == key)
                {
                    Refresh();
                }
                else
                {
                    _entry.TableEntryReference = key;
                }
            }
            else
            {
                _render(null);
            }
        }

        private void Refresh()
        {
            if (!string.IsNullOrEmpty(_key) && _binding.Value != null)
            {
                _render(_binding.Value);
            }
        }
    }
}
