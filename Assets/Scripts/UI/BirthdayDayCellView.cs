using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class BirthdayDayCellView : MonoBehaviour
    {
        private const float DisabledAlpha = 0.3f;

        [SerializeField, Tooltip("Button for this calendar cell.")] private Button _button;
        [SerializeField, Tooltip("Label for the day number.")] private TMP_Text _label;
        [SerializeField, Tooltip("Marker shown on the selected date.")] private GameObject _selectedMarker;
        [SerializeField, Tooltip("Optional marker shown on today's date.")] private GameObject _todayMarker;

        private int? _day;

        public event Action<int> Picked;
        public Button Button => _button;

        private void OnEnable() => _button.onClick.AddListener(Pick);
        private void OnDisable() => _button.onClick.RemoveListener(Pick);

        public void Render(int? day, bool selectable, bool selected, bool today)
        {
            _day = day;
            _button.interactable = day.HasValue && selectable;
            _label.enabled = day.HasValue;
            _label.alpha = selectable ? 1f : DisabledAlpha;
            if (day.HasValue)
            {
                _label.SetText("{0}", day.Value);
            }

            _selectedMarker.SetActive(day.HasValue && selected);
            if (_todayMarker != null)
            {
                _todayMarker.SetActive(day.HasValue && today);
            }
        }

        private void Pick()
        {
            if (_day.HasValue && _button.IsInteractable())
            {
                Picked?.Invoke(_day.Value);
            }
        }

        private void OnValidate()
        {
            if (_button == null || _label == null || _selectedMarker == null)
            {
                Debug.LogWarning($"[{nameof(BirthdayDayCellView)}] Assign the button, label and selected marker.", this);
            }
        }
    }
}
