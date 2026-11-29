using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Data;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace AlienFarms.Networking.Session
{
    [DisallowMultipleComponent]
    public sealed class LobbyBrowserService : MonoBehaviour
    {
        private const int PageSize = 6;

        [SerializeField] private LobbyBrowserChannel _browser;
        [SerializeField] private OnlineSessionChannel _session;
        [SerializeField] private OnlineSessionService _sessionService;
        [SerializeField] private LobbyConfigCatalog _catalog;
        [SerializeField] private NetworkSettings _settings;

        private readonly LobbyQueryThrottle _throttle = new LobbyQueryThrottle();
        private readonly List<OnlineLobbyListing> _listings = new List<OnlineLobbyListing>(PageSize);
        private CancellationTokenSource _queryCancellation;
        private bool _refreshPending;
        private bool _wasBrowsing;
        private bool _configured;

        private void OnEnable()
        {
            _configured = _browser != null && _session != null && _sessionService != null &&
                _catalog != null && _settings != null;
            if (!_configured)
            {
                return;
            }

            _browser.Changed += HandleBrowserChanged;
            _browser.RefreshRequested += RequestRefresh;
            HandleBrowserChanged();
        }

        private void OnDisable()
        {
            if (_configured)
            {
                _browser.Changed -= HandleBrowserChanged;
                _browser.RefreshRequested -= RequestRefresh;
            }

            _configured = false;
            _wasBrowsing = false;
            _queryCancellation?.Cancel();
        }

        private void HandleBrowserChanged()
        {
            bool browsing = _browser.IsBrowsing;
            if (_wasBrowsing == browsing)
            {
                return;
            }

            _wasBrowsing = browsing;
            if (browsing)
            {
                RequestRefresh();
            }
            else
            {
                _queryCancellation?.Cancel();
            }
        }

        private void RequestRefresh() => _refreshPending = true;

        private bool CanBrowse => _configured && _browser.IsBrowsing &&
            _session.Status == OnlineSessionStatus.Ready && !_sessionService.IsChangingAccount;

        private void Update()
        {
            if (!CanBrowse)
            {
                _queryCancellation?.Cancel();
                return;
            }

            if (_throttle.TryBegin(Time.realtimeSinceStartupAsDouble, _refreshPending))
            {
                _refreshPending = false;
                _ = QueryAsync();
            }
        }

        private async Task QueryAsync()
        {
            int page = _browser.PageIndex;
            int map = _browser.MapFilter;
            int mode = _browser.ModeFilter;
            string account = _session.LocalPlayerId;
            var cancellation = new CancellationTokenSource();
            _queryCancellation = cancellation;
            string errorKey = null;
            QuerySessionsResults result = null;
            try
            {
                _browser.SetThrottle(_throttle.NextManualAt);
                _browser.SetLoading();
                MatchMapDefinition mapDefinition = _catalog.GetMap(map);
                MatchModeDefinition modeDefinition = _catalog.GetMode(mode);
                var options = new QuerySessionsOptions
                {
                    Count = PageSize + 1,
                    Skip = Math.Min(page, int.MaxValue / PageSize) * PageSize,
                    FilterOptions = LobbyListingRules.BuildFilters(_settings.ProtocolVersion,
                        mapDefinition != null ? mapDefinition.Id : null,
                        modeDefinition != null ? modeDefinition.Id : null),
                    SortOptions = new List<SortOption> { new SortOption(SortOrder.Descending, SortField.CreationTime) }
                };
                result = await MultiplayerService.Instance.QuerySessionsAsync(options, cancellation.Token);
            }
            catch (Exception exception)
            {
                if (!cancellation.IsCancellationRequested)
                {
                    errorKey = OnlineSessionErrorMapper.FromException(exception) ?? OnlineSessionErrorKeys.ServicesUnavailable;
                }
            }
            finally
            {
                _queryCancellation = null;
                _throttle.Complete(Time.realtimeSinceStartupAsDouble, errorKey == OnlineSessionErrorKeys.RateLimited);
            }

            bool cancelled = cancellation.IsCancellationRequested;
            cancellation.Dispose();
            if (this == null || !_configured)
            {
                return;
            }

            _browser.SetThrottle(_throttle.NextManualAt);
            if (cancelled || !CanBrowse || account != _session.LocalPlayerId ||
                page != _browser.PageIndex || map != _browser.MapFilter || mode != _browser.ModeFilter)
            {
                RequestRefresh();
                return;
            }

            if (errorKey != null)
            {
                if (errorKey == OnlineSessionErrorKeys.RateLimited)
                {
                    RequestRefresh();
                }

                _browser.SetFailed(errorKey);
                return;
            }

            _listings.Clear();
            int pageCount = Math.Min(PageSize, result.Sessions.Count);
            for (int index = 0; index < pageCount; index++)
            {
                ISessionInfo session = result.Sessions[index];
                if (LobbyListingRules.TryCreateListing(session, _settings.ProtocolVersion, _catalog,
                    session != null && _session.WasKickedFrom(session.Id), out OnlineLobbyListing listing))
                {
                    _listings.Add(listing);
                }
            }

            bool hasNext = result.Sessions.Count > PageSize;
            _browser.SetResults(_listings, page, hasNext);
        }

        private void OnValidate()
        {
            if (_browser == null || _session == null || _sessionService == null || _catalog == null || _settings == null)
            {
                Debug.LogWarning($"[{nameof(LobbyBrowserService)}] Assign the browser and session channels, session service, catalog and network settings on '{name}'.", this);
            }
        }
    }
}
