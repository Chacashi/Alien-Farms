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
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _roomName;
        [SerializeField] private TMP_Text _hostName;
        [SerializeField] private TMP_Text _map;
        [SerializeField] private TMP_Text _mode;
        [SerializeField] private TMP_Text _capacity;
        [SerializeField] private TMP_Text _status;

        private string _sessionId;
        private OnlineTextBinding _mapText;
        private OnlineTextBinding _modeText;

        public event Action<string> JoinRequested;
        public Button Selectable => _button;

        private void Awake()
        {
            _mapText = new OnlineTextBinding(null, value => _map.SetText(value ?? "?"));
            _modeText = new OnlineTextBinding(null, value => _mode.SetText(value ?? "?"));
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(Join);
            _mapText.Enable();
            _modeText.Enable();
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(Join);
            _mapText.Disable();
            _modeText.Disable();
        }

        public void Render(in OnlineLobbyListing listing, LobbyConfigCatalog catalog)
        {
            _sessionId = listing.SessionId;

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
            _capacity.SetText("{0}/{1}", listing.PlayerCount, listing.MaxPlayers);
            _status.gameObject.SetActive(LobbyBrowserRules.RowStatusKey(listing) != null);
            _button.interactable = listing.IsJoinable;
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
