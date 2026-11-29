using System;
using System.Collections.Generic;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "LobbyBrowserChannel", menuName = "Alien Farms/Networking/Lobby Browser Channel (Runtime)")]
    public sealed class LobbyBrowserChannel : ScriptableObject
    {
        public const int AnyFilter = -1;

        private static int s_generation;

        [NonSerialized] private int _generation = -1;
        [NonSerialized] private LobbyBrowserStatus _status;
        [NonSerialized] private readonly List<OnlineLobbyListing> _listings = new List<OnlineLobbyListing>();
        [NonSerialized] private int _pageIndex;
        [NonSerialized] private bool _hasNextPage;
        [NonSerialized] private string _lastErrorKey;
        [NonSerialized] private double _nextManualAt;
        [NonSerialized] private bool _isBrowsing;
        [NonSerialized] private int _mapFilter;
        [NonSerialized] private int _modeFilter;

        public event Action Changed;
        public event Action RefreshRequested;

        public LobbyBrowserStatus Status => IsCurrent ? _status : LobbyBrowserStatus.Idle;
        public int ListingCount => IsCurrent ? _listings.Count : 0;
        public int PageIndex => IsCurrent ? _pageIndex : 0;
        public bool HasNextPage => IsCurrent && _hasNextPage;
        public string LastErrorKey => IsCurrent ? _lastErrorKey : null;
        public double NextManualAt => IsCurrent ? _nextManualAt : 0d;
        public bool IsBrowsing => IsCurrent && _isBrowsing;
        public int MapFilter => IsCurrent ? _mapFilter : AnyFilter;
        public int ModeFilter => IsCurrent ? _modeFilter : AnyFilter;

        private bool IsCurrent => _generation == s_generation;

        private void OnEnable()
        {
            hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }

        public OnlineLobbyListing GetListing(int index)
        {
            if ((uint)index >= (uint)ListingCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _listings[index];
        }

        public void SetBrowsing(bool isBrowsing)
        {
            EnsureCurrent();
            if (_isBrowsing == isBrowsing)
            {
                return;
            }

            _isBrowsing = isBrowsing;
            Changed?.Invoke();
        }

        public bool RequestRefresh()
        {
            Action request = RefreshRequested;
            if (request == null)
            {
                return false;
            }

            request.Invoke();
            return true;
        }

        public bool RequestPage(int pageIndex)
        {
            Action request = RefreshRequested;
            if (pageIndex < 0 || pageIndex == PageIndex || request == null)
            {
                return false;
            }

            EnsureCurrent();
            _pageIndex = pageIndex;
            ClearResults();
            Changed?.Invoke();
            request.Invoke();
            return true;
        }

        public void SetFilters(int mapFilter, int modeFilter)
        {
            EnsureCurrent();
            mapFilter = Mathf.Max(AnyFilter, mapFilter);
            modeFilter = Mathf.Max(AnyFilter, modeFilter);
            if (_mapFilter == mapFilter && _modeFilter == modeFilter)
            {
                return;
            }

            _mapFilter = mapFilter;
            _modeFilter = modeFilter;
            _pageIndex = 0;
            ClearResults();
            Changed?.Invoke();
            RequestRefresh();
        }

        public void SetLoading()
        {
            EnsureCurrent();
            if (_status == LobbyBrowserStatus.Loading)
            {
                return;
            }

            _status = LobbyBrowserStatus.Loading;
            _lastErrorKey = null;
            Changed?.Invoke();
        }

        public void SetResults(IReadOnlyList<OnlineLobbyListing> listings, int pageIndex, bool hasNextPage)
        {
            EnsureCurrent();
            _listings.Clear();
            if (listings != null)
            {
                for (int i = 0; i < listings.Count; i++)
                {
                    _listings.Add(listings[i]);
                }
            }

            _pageIndex = Mathf.Max(0, pageIndex);
            _hasNextPage = hasNextPage;
            _lastErrorKey = null;
            _status = LobbyBrowserStatus.Loaded;
            Changed?.Invoke();
        }

        public void SetFailed(string errorKey)
        {
            EnsureCurrent();
            ClearResults();
            _status = LobbyBrowserStatus.Failed;
            _lastErrorKey = errorKey;
            Changed?.Invoke();
        }

        public void SetThrottle(double nextManualAt)
        {
            EnsureCurrent();
            if (_nextManualAt == nextManualAt)
            {
                return;
            }

            _nextManualAt = nextManualAt;
            Changed?.Invoke();
        }

        private void ClearResults()
        {
            _listings.Clear();
            _hasNextPage = false;
            _lastErrorKey = null;
            _status = LobbyBrowserStatus.Idle;
        }

        private void EnsureCurrent()
        {
            if (IsCurrent)
            {
                return;
            }

            _generation = s_generation;
            ClearResults();
            _pageIndex = 0;
            _nextManualAt = 0d;
            _isBrowsing = false;
            _mapFilter = AnyFilter;
            _modeFilter = AnyFilter;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_generation++;
        }
    }
}
