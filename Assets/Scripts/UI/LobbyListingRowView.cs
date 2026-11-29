using System;
using AlienFarms.Core;
using AlienFarms.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class LobbyListingRowView : MonoBehaviour
    {
        [Header("Listing Controls")]
        [SerializeField, Tooltip("Button used to join the listed room.")] private Button _button;
        [SerializeField, Tooltip("Label for the listed room name.")] private TMP_Text _roomName;
        [SerializeField, Tooltip("Label for the room host name.")] private TMP_Text _hostName;
        [SerializeField, Tooltip("Label for the localized map name.")] private TMP_Text _map;
        [SerializeField, Tooltip("Label for the localized mode name.")] private TMP_Text _mode;
        [SerializeField, Tooltip("Label for occupied and total seats.")] private TMP_Text _capacity;
        [SerializeField, Tooltip("Status indicator shown when the room has a join restriction.")] private TMP_Text _status;

        private string _sessionId;
        private OnlineTextBinding _mapText;
        private OnlineTextBinding _modeText;
        private OnlineTextBinding _capacityText;
        private string _capacityFormat;
        private int _playerCount;
        private int _maxPlayers;

        public event Action<string> JoinRequested;
        public Button Selectable => _button;

        private void Awake()
        {
            _mapText = new OnlineTextBinding(null, value => _map.SetText(value ?? "?"));
            _modeText = new OnlineTextBinding(null, value => _mode.SetText(value ?? "?"));
            _capacityText = new OnlineTextBinding(LocalizationKeys.OnlineBrowseCapacity, SetCapacityFormat);
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(Join);
            _mapText.Enable();
            _modeText.Enable();
            _capacityText.Enable();
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(Join);
            _mapText.Disable();
            _modeText.Disable();
            _capacityText.Disable();
        }

        public void Render(in OnlineLobbyListing listing, LobbyConfigCatalog catalog)
        {
            _sessionId = listing.SessionId;
            _playerCount = listing.PlayerCount;
            _maxPlayers = listing.MaxPlayers;

            gameObject.SetActive(true);
            _roomName.SetText(listing.Name ?? string.Empty);
            _hostName.SetText(listing.HostName ?? string.Empty);
            string mapKey = catalog.GetMap(listing.MapIndex)?.NameKey;
            string modeKey = catalog.GetMode(listing.ModeIndex)?.NameKey;
            if (mapKey == null)
            {
                _map.SetText("?");
            }

            if (modeKey == null)
            {
                _mode.SetText("?");
            }


            _mapText.SetKey(mapKey);
            _modeText.SetKey(modeKey);
            RenderCapacity();
            _status.gameObject.SetActive(LobbyBrowserRules.RowStatusKey(listing) != null);
            _button.interactable = listing.IsJoinable;
        }

        private void SetCapacityFormat(string format)
        {
            _capacityFormat = format;
            RenderCapacity();
        }

        private void RenderCapacity()
        {
            if (_capacityFormat != null)
            {
                _capacity.SetText(_capacityFormat, _playerCount, _maxPlayers);
            }
        }

        private void Join()
        {
            if (_button.IsInteractable())
            {
                JoinRequested?.Invoke(_sessionId);
            }
        }

        private void OnValidate()
        {
            if (_button == null || _roomName == null || _hostName == null || _map == null
                || _mode == null || _capacity == null || _status == null)
            {
                Debug.LogWarning($"[{nameof(LobbyListingRowView)}] Missing button or listing text on '{name}'.", this);
            }
        }
    }
}
