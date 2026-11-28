using System;
using System.Collections.Generic;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "OnlineAccountChannel", menuName = "Alien Farms/Networking/Online Account Channel (Runtime)")]
    public sealed class OnlineAccountChannel : ScriptableObject
    {
        private static int s_generation;

        [NonSerialized] private int _generation = -1;
        [NonSerialized] private AccountStatus _status;
        [NonSerialized] private AccountProvider _provider;
        [NonSerialized] private bool _signedIn;
        [NonSerialized] private bool _available;
        [NonSerialized] private string _lastErrorKey;
        [NonSerialized] private string _lastInfoKey;
        private Action _googleSignInRequested;
        private Action _cancelRequested;
        private Action _signOutRequested;

        public event Action Changed;

        public event Action GoogleSignInRequested
        {
            add { EnsureCurrent(); _googleSignInRequested += value; }
            remove => _googleSignInRequested -= value;
        }

        public event Action CancelRequested
        {
            add { EnsureCurrent(); _cancelRequested += value; }
            remove => _cancelRequested -= value;
        }

        public event Action SignOutRequested
        {
            add { EnsureCurrent(); _signOutRequested += value; }
            remove => _signOutRequested -= value;
        }

        public AccountStatus Status => IsCurrent ? _status : AccountStatus.Unavailable;
        public AccountProvider Provider => IsCurrent ? _provider : AccountProvider.Unknown;
        public bool IsGoogleLinked => Provider == AccountProvider.Google;
        public bool IsSignedIn => IsCurrent && _signedIn;
        public bool IsAvailable => IsCurrent && _available;
        public string LastErrorKey => IsCurrent ? _lastErrorKey : null;
        public string LastInfoKey => IsCurrent ? _lastInfoKey : null;

        private bool IsCurrent => _generation == s_generation;

        private void OnEnable() => hideFlags |= HideFlags.DontUnloadUnusedAsset;

        public bool RequestGoogleSignIn() => Dispatch(_googleSignInRequested);
        public bool RequestCancel() => Status == AccountStatus.AwaitingBrowser && Dispatch(_cancelRequested);
        public bool RequestSignOut() => Dispatch(_signOutRequested);

        public void SetStatus(AccountStatus value) => Set(ref _status, value);
        public void SetProvider(AccountProvider value) => Set(ref _provider, value);
        public void SetSignedIn(bool value) => Set(ref _signedIn, value);
        public void SetAvailable(bool value) => Set(ref _available, value);
        public void SetError(string value) => Set(ref _lastErrorKey, value);
        public void SetInfo(string value) => Set(ref _lastInfoKey, value);

        public void ClearMessages()
        {
            EnsureCurrent();
            if (_lastErrorKey == null && _lastInfoKey == null)
            {
                return;
            }

            _lastErrorKey = null;
            _lastInfoKey = null;
            Changed?.Invoke();
        }

        private bool Dispatch(Action request)
        {
            if (!IsCurrent || request == null)
            {
                return Reject();
            }

            ClearMessages();
            request();
            return true;
        }

        private bool Reject()
        {
            SetError(AccountErrorKeys.NotConfigured);
            return false;
        }

        private void Set<T>(ref T field, T value)
        {
            EnsureCurrent();
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            Changed?.Invoke();
        }

        private void EnsureCurrent()
        {
            if (IsCurrent)
            {
                return;
            }

            _generation = s_generation;
            _status = AccountStatus.Unavailable;
            _provider = AccountProvider.Unknown;
            _signedIn = false;
            _available = false;
            _lastErrorKey = null;
            _lastInfoKey = null;
            _googleSignInRequested = null;
            _cancelRequested = null;
            _signOutRequested = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_generation++;
    }
}
