using AlienFarms.Core;
using AlienFarms.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class CreateRoomView : MonoBehaviour
    {
        [Header("Room Form")]
        [SerializeField, Tooltip("Catalog of available maps and modes.")] private LobbyConfigCatalog _catalog;
        [SerializeField, Tooltip("Input for the room name.")] private TMP_InputField _roomName;
        [SerializeField, Tooltip("Placeholder showing the suggested room name.")] private TMP_Text _namePlaceholder;
        [SerializeField, Tooltip("Selector for public or private visibility.")] private StepperSelector _visibility;
        [SerializeField, Tooltip("Selector for maximum room capacity.")] private StepperSelector _maxPlayers;
        [SerializeField, Tooltip("Selector for the room map.")] private StepperSelector _map;
        [SerializeField, Tooltip("Selector for the room mode.")] private StepperSelector _mode;
        [Header("Actions")]
        [SerializeField, Tooltip("Button that submits the room options.")] private Button _confirm;
        [SerializeField, Tooltip("Button that returns to the online hub.")] private Button _back;

        private OnlineTextBinding _nameText;
        private OnlineTextBinding _visibilityText;
        private OnlineTextBinding _mapText;
        private OnlineTextBinding _modeText;
        private string _nickname;
        private string _nameFormat;
        private string _defaultName;
        private bool _isPublic;
        private int _players;
        private int _mapIndex;
        private int _modeIndex;

        public GameObject FirstSelected => _roomName.gameObject;

        public OnlineRoomOptions Options => new OnlineRoomOptions(
            string.IsNullOrWhiteSpace(_roomName.text) ? _defaultName : _roomName.text,
            _isPublic, _players, _mapIndex, _modeIndex);

        private void Awake()
        {
            _nameText = new OnlineTextBinding(LocalizationKeys.OnlineCreateNameDefault, SetNameFormat);
            _visibilityText = new OnlineTextBinding(LocalizationKeys.OnlineCreatePublic, _visibility.RenderText);
            _mapText = new OnlineTextBinding(null, _map.RenderText);
            _modeText = new OnlineTextBinding(null, _mode.RenderText);
        }

        private void OnEnable()
        {
            _nameText.Enable();
            _visibilityText.Enable();
            _mapText.Enable();
            _modeText.Enable();
            _visibility.Stepped += StepVisibility;
            _maxPlayers.Stepped += StepPlayers;
            _map.Stepped += StepMap;
            _mode.Stepped += StepMode;
        }

        private void OnDisable()
        {
            _nameText.Disable();
            _visibilityText.Disable();
            _mapText.Disable();
            _modeText.Disable();
            _visibility.Stepped -= StepVisibility;
            _maxPlayers.Stepped -= StepPlayers;
            _map.Stepped -= StepMap;
            _mode.Stepped -= StepMode;
        }

        public void ResetForm(string nickname)
        {
            _nickname = nickname;
            _isPublic = true;
            _players = _catalog.MaxPlayersRange(NetworkSettings.SessionCapacity).Max;
            _mapIndex = _catalog.ClampMap(-1);
            _modeIndex = _catalog.ClampMode(-1);
            _roomName.SetTextWithoutNotify(string.Empty);
            RenderName();
            RenderOptions();
        }

        private void SetNameFormat(string format)
        {
            _nameFormat = format;
            RenderName();
        }

        private void RenderName()
        {
            _defaultName = _nameFormat != null ? string.Format(_nameFormat, _nickname) : _nickname;
            _namePlaceholder.SetText(_defaultName ?? string.Empty);
        }

        private void RenderOptions()
        {
            var range = _catalog.MaxPlayersRange(NetworkSettings.SessionCapacity);
            _visibility.SetInteractable(true);
            _visibilityText.SetKey(_isPublic ? LocalizationKeys.OnlineCreatePublic : LocalizationKeys.OnlineCreatePrivate);
            _maxPlayers.Render(_players, range.Min < range.Max);
            _map.SetInteractable(_catalog.MapCount > 1);
            _mode.SetInteractable(_catalog.ModeCount > 1);
            _mapText.SetKey(_catalog.GetMap(_mapIndex)?.NameKey);
            _modeText.SetKey(_catalog.GetMode(_modeIndex)?.NameKey);

            Selectable last = null;
            OnlineVerticalNavigation.Append(ref last, _roomName);
            OnlineVerticalNavigation.Append(ref last, _visibility.Selectable);
            OnlineVerticalNavigation.Append(ref last, _maxPlayers.Selectable);
            OnlineVerticalNavigation.Append(ref last, _map.Selectable);
            OnlineVerticalNavigation.Append(ref last, _mode.Selectable);
            OnlineVerticalNavigation.Append(ref last, _confirm);
            OnlineVerticalNavigation.Append(ref last, _back);
        }

        private void StepVisibility(int direction)
        {
            _isPublic = !_isPublic;
            RenderOptions();
        }

        private void StepPlayers(int direction)
        {
            var range = _catalog.MaxPlayersRange(NetworkSettings.SessionCapacity);
            _players = Mathf.Clamp(_players + direction, range.Min, range.Max);
            RenderOptions();
        }

        private void StepMap(int direction)
        {
            _mapIndex = Mathf.Clamp(_mapIndex + direction, 0, _catalog.MapCount - 1);
            RenderOptions();
        }

        private void StepMode(int direction)
        {
            _modeIndex = Mathf.Clamp(_modeIndex + direction, 0, _catalog.ModeCount - 1);
            RenderOptions();
        }

        private void OnValidate()
        {
            if (_catalog == null || _roomName == null || _namePlaceholder == null || _visibility == null
                || _maxPlayers == null || _map == null || _mode == null || _confirm == null || _back == null)
            {
                Debug.LogWarning($"[{nameof(CreateRoomView)}] Assign catalog and all form controls on '{name}'.", this);
            }
        }
    }
}
