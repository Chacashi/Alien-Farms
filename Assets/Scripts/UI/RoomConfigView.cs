using System;
using AlienFarms.Core;
using AlienFarms.Data;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class RoomConfigView : MonoBehaviour
    {
        [Header("Room Configuration")]
        [SerializeField, Tooltip("Catalog used to populate the map and mode selectors.")] private LobbyConfigCatalog _catalog;
        [SerializeField, Tooltip("Selector the host uses to change the map.")] private StepperSelector _map;
        [SerializeField, Tooltip("Selector the host uses to change the mode.")] private StepperSelector _mode;

        private OnlineLobbyConfig _config;
        private OnlineTextBinding _mapText;
        private OnlineTextBinding _modeText;

        public event Action<int, int> ConfigRequested;
        public Selectable MapSelectable => _map.Selectable;
        public Selectable ModeSelectable => _mode.Selectable;

        private void Awake()
        {
            _mapText = new OnlineTextBinding(null, _map.RenderText);
            _modeText = new OnlineTextBinding(null, _mode.RenderText);
        }

        private void OnEnable()
        {
            _mapText.Enable();
            _modeText.Enable();
            _map.Stepped += StepMap;
            _mode.Stepped += StepMode;
        }

        private void OnDisable()
        {
            _mapText.Disable();
            _modeText.Disable();
            _map.Stepped -= StepMap;
            _mode.Stepped -= StepMode;
        }

        public void Render(in OnlineLobbyConfig config, bool editable)
        {
            _config = config;
            _map.SetInteractable(editable && _catalog.MapCount > 1);
            _mode.SetInteractable(editable && _catalog.ModeCount > 1);
            _mapText.SetKey(_catalog.GetMap(config.MapIndex)?.NameKey);
            _modeText.SetKey(_catalog.GetMode(config.ModeIndex)?.NameKey);
        }

        private void StepMap(int direction)
        {
            int next = Mathf.Clamp(_config.MapIndex + direction, 0, _catalog.MapCount - 1);
            if (next != _config.MapIndex)
            {
                ConfigRequested?.Invoke(next, _config.ModeIndex);
            }
        }

        private void StepMode(int direction)
        {
            int next = Mathf.Clamp(_config.ModeIndex + direction, 0, _catalog.ModeCount - 1);
            if (next != _config.ModeIndex)
            {
                ConfigRequested?.Invoke(_config.MapIndex, next);
            }
        }

        private void OnValidate()
        {
            if (_catalog == null || _map == null || _mode == null)
            {
                Debug.LogWarning($"[{nameof(RoomConfigView)}] Assign catalog and both steppers on '{name}'.", this);
            }
        }
    }
}
