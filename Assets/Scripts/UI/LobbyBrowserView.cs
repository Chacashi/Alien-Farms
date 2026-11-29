using System;
using AlienFarms.Core;
using AlienFarms.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class LobbyBrowserView : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField, Tooltip("Channel that provides the current public lobby listings.")] private LobbyBrowserChannel _channel;
        [SerializeField, Tooltip("Catalog used to populate filters and resolve listing names.")] private LobbyConfigCatalog _catalog;
        [Header("Filters")]
        [SerializeField, Tooltip("Selector that filters rooms by map.")] private StepperSelector _map;
        [SerializeField, Tooltip("Selector that filters rooms by mode.")] private StepperSelector _mode;
        [Header("Listings")]
        [SerializeField, Tooltip("Reusable row views in display order, one per slot on a page.")] private LobbyListingRowView[] _rows = new LobbyListingRowView[LobbyBrowserRules.PageSize];
        [SerializeField, Tooltip("Label for the loading or empty state.")] private TMP_Text _status;
        [Header("Navigation")]
        [SerializeField, Tooltip("Button that opens the previous page.")] private Button _previous;
        [SerializeField, Tooltip("Button that opens the next page.")] private Button _next;
        [SerializeField, Tooltip("Label for the current page number.")] private TMP_Text _page;
        [SerializeField, Tooltip("Button that requests fresh listings.")] private Button _refresh;
        [SerializeField, Tooltip("Refresh button label showing the cooldown when active.")] private TMP_Text _refreshLabel;
        [SerializeField, Tooltip("Button that opens the join-by-code screen.")] private Button _joinCode;
        [SerializeField, Tooltip("Button that returns to the online hub.")] private Button _back;

        private OnlineTextBinding _mapText;
        private OnlineTextBinding _modeText;
        private OnlineTextBinding _statusText;
        private OnlineTextBinding _pageText;
        private OnlineTextBinding _refreshText;
        private string _pageFormat;
        private string _refreshFormat;
        private int _seconds = -1;

        public event Action<string> JoinRequested;
        public event Action Changed;

        public GameObject FirstSelected
        {
            get
            {
                foreach (LobbyListingRowView row in _rows)
                {
                    if (OnlineVerticalNavigation.IsUsable(row.Selectable))
                    {
                        return row.Selectable.gameObject;
                    }
                }

                return _refresh.gameObject;
            }
        }

        private void Awake()
        {
            _mapText = new OnlineTextBinding(LocalizationKeys.OnlineBrowseFilterAny, _map.RenderText);
            _modeText = new OnlineTextBinding(LocalizationKeys.OnlineBrowseFilterAny, _mode.RenderText);
            _statusText = new OnlineTextBinding(LocalizationKeys.OnlineBrowseLoading, _status);
            _pageText = new OnlineTextBinding(LocalizationKeys.OnlineBrowsePage, SetPageFormat);
            _refreshText = new OnlineTextBinding(LocalizationKeys.OnlineBrowseRefresh, SetRefreshFormat);
        }

        private void OnEnable()
        {
            _channel.Changed += HandleChanged;
            _map.Stepped += StepMap;
            _mode.Stepped += StepMode;
            _previous.onClick.AddListener(Previous);
            _next.onClick.AddListener(Next);
            _refresh.onClick.AddListener(Refresh);
            foreach (LobbyListingRowView row in _rows)
            {
                row.JoinRequested += Join;
            }

            _mapText.Enable();
            _modeText.Enable();
            _statusText.Enable();
            _pageText.Enable();
            _refreshText.Enable();
            _channel.SetBrowsing(true);
        }

        private void OnDisable()
        {
            _channel.Changed -= HandleChanged;
            _channel.SetBrowsing(false);
            _map.Stepped -= StepMap;
            _mode.Stepped -= StepMode;
            _previous.onClick.RemoveListener(Previous);
            _next.onClick.RemoveListener(Next);
            _refresh.onClick.RemoveListener(Refresh);
            foreach (LobbyListingRowView row in _rows)
            {
                row.JoinRequested -= Join;
            }

            _mapText.Disable();
            _modeText.Disable();
            _statusText.Disable();
            _pageText.Disable();
            _refreshText.Disable();
        }

        private void Update() => RenderRefreshCountdown();

        private void RenderRefreshCountdown()
        {
            int seconds = LobbyBrowserRules.RefreshSeconds(_channel.NextManualAt, Time.realtimeSinceStartupAsDouble);
            if (seconds == _seconds)
            {
                return;
            }

            bool updateKey = (_seconds <= 0) != (seconds <= 0);
            _seconds = seconds;
            if (updateKey)
            {
                _refreshFormat = null;
                _refreshText.SetKey(seconds > 0 ? LocalizationKeys.OnlineBrowseRefreshWait : LocalizationKeys.OnlineBrowseRefresh);
            }
            else
            {
                RenderRefreshLabel();
            }
        }

        public void Render()
        {
            bool loading = _channel.Status == LobbyBrowserStatus.Loading;
            int count = _channel.ListingCount;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (i < count)
                {
                    _rows[i].Render(_channel.GetListing(i), _catalog);
                }
                else
                {
                    _rows[i].gameObject.SetActive(false);
                }
            }

            _map.SetInteractable(_catalog.MapCount > 0);
            _mode.SetInteractable(_catalog.ModeCount > 0);
            _mapText.SetKey(_catalog.GetMap(_channel.MapFilter)?.NameKey ?? LocalizationKeys.OnlineBrowseFilterAny);
            _modeText.SetKey(_catalog.GetMode(_channel.ModeFilter)?.NameKey ?? LocalizationKeys.OnlineBrowseFilterAny);

            string key = _channel.Status switch
            {
                LobbyBrowserStatus.Loaded when count == 0 => LocalizationKeys.OnlineBrowseEmpty,
                LobbyBrowserStatus.Failed => _channel.LastErrorKey ?? LocalizationKeys.OnlineErrorUnknown,
                LobbyBrowserStatus.Loading or LobbyBrowserStatus.Idle => LocalizationKeys.OnlineBrowseLoading,
                _ => null
            };
            _status.gameObject.SetActive(key != null);
            _statusText.SetKey(key);
            _previous.interactable = LobbyBrowserRules.CanPage(_channel.PageIndex, _channel.HasNextPage, loading, -1);
            _next.interactable = LobbyBrowserRules.CanPage(_channel.PageIndex, _channel.HasNextPage, loading, 1);
            RenderPage();
            RenderRefreshCountdown();
            RewireNavigation();
        }

        private void HandleChanged() => Changed?.Invoke();

        private void RewireNavigation()
        {
            Selectable last = null;
            OnlineVerticalNavigation.Append(ref last, _map.Selectable);
            OnlineVerticalNavigation.Append(ref last, _mode.Selectable);
            foreach (LobbyListingRowView row in _rows)
            {
                OnlineVerticalNavigation.Append(ref last, row.Selectable);
            }

            OnlineVerticalNavigation.Append(ref last, _previous);
            OnlineVerticalNavigation.Append(ref last, _next, _previous.interactable);
            OnlineVerticalNavigation.Append(ref last, _refresh);
            OnlineVerticalNavigation.Append(ref last, _joinCode);
            OnlineVerticalNavigation.Append(ref last, _back);
        }

        private void StepMap(int step) => _channel.SetFilters(
            StepFilter(_channel.MapFilter, step, _catalog.MapCount), _channel.ModeFilter);

        private void StepMode(int step) => _channel.SetFilters(
            _channel.MapFilter, StepFilter(_channel.ModeFilter, step, _catalog.ModeCount));

        private static int StepFilter(int index, int step, int count) =>
            (index + 1 + step + count + 1) % (count + 1) - 1;

        private void Previous() => _channel.RequestPage(_channel.PageIndex - 1);
        private void Next() => _channel.RequestPage(_channel.PageIndex + 1);
        private void Join(string sessionId) => JoinRequested?.Invoke(sessionId);

        private void Refresh()
        {
            if (_channel.Status != LobbyBrowserStatus.Loading && Time.realtimeSinceStartupAsDouble >= _channel.NextManualAt)
            {
                _channel.RequestRefresh();
            }
        }

        private void SetPageFormat(string format)
        {
            _pageFormat = format;
            RenderPage();
        }

        private void RenderPage()
        {
            if (_pageFormat != null)
            {
                _page.SetText(_pageFormat, _channel.PageIndex + 1);
            }
        }

        private void SetRefreshFormat(string format)
        {
            _refreshFormat = format;
            RenderRefreshLabel();
        }

        private void RenderRefreshLabel()
        {
            if (_refreshFormat != null)
            {
                _refreshLabel.SetText(_refreshFormat, _seconds);
            }
        }

        private void OnValidate()
        {
            if (_channel == null || _catalog == null || _map == null || _mode == null || _status == null
                || _previous == null || _next == null || _page == null || _refresh == null || _refreshLabel == null
                || _joinCode == null || _back == null || _rows == null || _rows.Length != LobbyBrowserRules.PageSize
                || Array.Exists(_rows, row => row == null))
            {
                Debug.LogWarning($"[{nameof(LobbyBrowserView)}] Assign all controls and six listing rows on '{name}'.", this);
            }
        }
    }
}
