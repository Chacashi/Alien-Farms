using System;
using System.Threading;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Networking.Session;
using Unity.Services.Core;
using UnityEngine;

namespace AlienFarms.Networking.Account
{
    [DisallowMultipleComponent]
    public sealed class OnlineAccountService : MonoBehaviour
    {
        [SerializeField] private GoogleAuthSettings _settings;
        [SerializeField] private OnlineAccountChannel _channel;
        [SerializeField] private OnlineSessionChannel _sessionChannel;
        [SerializeField] private OnlineSessionService _sessionService;

        private IGoogleIdTokenProvider _provider;
        private UgsAccountGateway _gateway;
        private GoogleAccountFlow _flow;
        private CancellationTokenSource _changeCancellation;
        private string _checkedPlayerId;
        private AccountProvider _lastKnownProvider;
        private int _lifetime;
        private int _queryVersion;
        private bool _warnedUnavailable;

        private bool HasReferences =>
            _settings != null && _channel != null && _sessionChannel != null && _sessionService != null;

        private void OnValidate()
        {
            if (!HasReferences)
            {
                WarnUnavailable();
            }
        }

        private void OnEnable()
        {
            if (HasReferences && _settings.IsConfigured)
            {
                _provider = GoogleIdTokenProviderFactory.Create(_settings);
            }

            if (_provider == null || !_provider.IsSupported)
            {
                if (_channel != null)
                {
                    _channel.SetAvailable(false);
                }
                WarnUnavailable();
                return;
            }

            _channel.GoogleSignInRequested += HandleGoogleSignIn;
            _channel.SignOutRequested += HandleSignOut;
            _channel.CancelRequested += HandleCancel;
            _sessionChannel.Changed += HandleSessionChanged;
            _channel.SetStatus(AccountStatus.Idle);
            _channel.SetAvailable(true);
            HandleSessionChanged();
        }

        private void OnDisable()
        {
            _lifetime++;
            if (_sessionChannel != null)
            {
                _sessionChannel.Changed -= HandleSessionChanged;
            }

            if (_channel != null)
            {
                _channel.GoogleSignInRequested -= HandleGoogleSignIn;
                _channel.SignOutRequested -= HandleSignOut;
                _channel.CancelRequested -= HandleCancel;
                _channel.SetAvailable(false);
                _channel.SetStatus(AccountStatus.Unavailable);
                _channel.SetSignedIn(false);
                _channel.SetProvider(AccountProvider.Unknown);
                _channel.ClearMessages();
            }

            _changeCancellation?.Cancel();
            _provider?.Dispose();
            _provider = null;
            _checkedPlayerId = null;
        }

        private void WarnUnavailable()
        {
            if (_warnedUnavailable)
            {
                return;
            }

            _warnedUnavailable = true;
            Debug.LogWarning($"[{nameof(OnlineAccountService)}] Google sign-in is unavailable. Check the account references and OAuth settings.", this);
        }

        private void HandleGoogleSignIn() => ChangeAccount(signOut: false);

        private void HandleSignOut() => ChangeAccount(signOut: true);

        private void HandleCancel()
        {
            if (_channel.Status == AccountStatus.AwaitingBrowser)
            {
                _changeCancellation?.Cancel();
            }
        }

        private void EnsureGateway()
        {
            if (_gateway == null)
            {
                _gateway = new UgsAccountGateway(_sessionService.Bootstrapper);
                _flow = new GoogleAccountFlow(_gateway);
            }
        }

        private async void HandleSessionChanged()
        {
            if (_sessionChannel.Status == OnlineSessionStatus.SignedOut)
            {
                _queryVersion++;
                _checkedPlayerId = null;
                _channel.SetSignedIn(false);
                _channel.SetProvider(AccountProvider.Unknown);
                if (_channel.Status == AccountStatus.Checking)
                {
                    _channel.SetStatus(AccountStatus.Idle);
                }

                return;
            }

            string playerId = _sessionChannel.LocalPlayerId;
            if (_sessionChannel.Status != OnlineSessionStatus.Ready || _changeCancellation != null ||
                _sessionService.IsChangingAccount || string.IsNullOrEmpty(playerId))
            {
                return;
            }

            PublishSessionReset();
            if (_checkedPlayerId == playerId)
            {
                return;
            }

            int lifetime = _lifetime;
            int queryVersion = ++_queryVersion;
            _checkedPlayerId = playerId;
            try
            {
                _channel.SetStatus(AccountStatus.Checking);
                _channel.SetSignedIn(true);
                EnsureGateway();
                GoogleLinkQuery result = await _gateway.QueryGoogleLinkAsync();
                if (IsCurrentQuery(lifetime, queryVersion))
                {
                    AccountProvider provider = result.Ok
                        ? (result.IsLinked ? AccountProvider.Google : AccountProvider.Anonymous)
                        : AccountProvider.Unknown;
                    PublishProvider(provider);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[{nameof(OnlineAccountService)}] Google link check failed: {exception.GetType().Name}", this);
            }
            finally
            {
                if (IsCurrentQuery(lifetime, queryVersion) && _channel.Status == AccountStatus.Checking)
                {
                    _channel.SetStatus(AccountStatus.Idle);
                }
            }
        }

        private bool IsCurrentQuery(int lifetime, int queryVersion) =>
            this != null && lifetime == _lifetime && queryVersion == _queryVersion;

        private void PublishProvider(AccountProvider provider)
        {
            _lastKnownProvider = provider;
            _channel.SetProvider(provider);
        }

        private async void ChangeAccount(bool signOut)
        {
            if (_provider == null || !_provider.IsSupported || !_settings.IsConfigured)
            {
                _channel.SetError(AccountErrorKeys.NotConfigured);
                return;
            }

            OnlineSessionService session = _sessionService;
            if (!GoogleAccountRules.CanChangeAccount(_sessionChannel.Status, _channel.Status, _sessionChannel.HasRejoinOffer) ||
                _changeCancellation != null || !session.TryBeginAccountChange())
            {
                _channel.SetError(AccountErrorKeys.Busy);
                return;
            }

            int lifetime = _lifetime;
            using var cancellation = new CancellationTokenSource();
            _changeCancellation = cancellation;
            try
            {
                EnsureGateway();
                AccountChangeResult result;
                if (signOut)
                {
                    _channel.SetStatus(AccountStatus.SigningOut);
                    result = await _flow.SignOutToGuestAsync();
                }
                else
                {
                    _channel.SetStatus(AccountStatus.AwaitingBrowser);
                    GoogleIdTokenResult token = await _provider.RequestIdTokenAsync(cancellation.Token);
                    if (this == null || lifetime != _lifetime || cancellation.IsCancellationRequested)
                    {
                        return;
                    }

                    if (token.Outcome != GoogleIdTokenOutcome.Success)
                    {
                        _channel.SetError(token.Outcome switch
                        {
                            GoogleIdTokenOutcome.Cancelled => null,
                            GoogleIdTokenOutcome.TimedOut => AccountErrorKeys.Timeout,
                            _ => token.ErrorKey ?? AccountErrorKeys.GoogleFailed
                        });
                        return;
                    }

                    if (!_gateway.IsSignedIn)
                    {
                        _channel.SetError(AccountErrorKeys.GoogleFailed);
                        return;
                    }

                    result = await _flow.LinkOrSwitchAsync(token.IdToken, phase =>
                    {
                        if (this != null && lifetime == _lifetime)
                        {
                            _channel.SetStatus(phase);
                        }
                    });
                }

                if (this == null || lifetime != _lifetime)
                {
                    return;
                }

                PublishResult(result);
            }
            catch (RequestFailedException)
            {
                if (this != null && lifetime == _lifetime)
                {
                    _channel.SetError(signOut ? AccountErrorKeys.SignOutFailed : AccountErrorKeys.GoogleFailed);
                }
            }
            finally
            {
                _changeCancellation = null;
                if (session != null)
                {
                    session.EndAccountChange();
                }

                if (this != null && lifetime == _lifetime && _channel.Status != AccountStatus.Checking)
                {
                    _channel.SetStatus(AccountStatus.Idle);
                }

                // A re-enabled service can synchronize the current player once the old lock is released.
                if (this != null && isActiveAndEnabled && _provider != null && _provider.IsSupported)
                {
                    HandleSessionChanged();
                }
            }
        }

        private void PublishResult(AccountChangeResult result)
        {
            switch (result.Outcome)
            {
                case AccountChangeOutcome.Linked:
                case AccountChangeOutcome.Switched:
                    _checkedPlayerId = _gateway.PlayerId;
                    PublishProvider(AccountProvider.Google);
                    break;
                case AccountChangeOutcome.SignedOutToGuest:
                    _checkedPlayerId = _gateway.PlayerId;
                    PublishProvider(AccountProvider.Anonymous);
                    break;
            }

            _channel.SetSignedIn(_gateway.IsSignedIn);
            _channel.SetError(result.ErrorKey);
            _channel.SetInfo(result.InfoKey);
        }

        private void PublishSessionReset()
        {
            UgsBootstrapper bootstrapper = _sessionService.Bootstrapper;
            if (bootstrapper != null && bootstrapper.SessionWasReset)
            {
                bool wasGoogle = _lastKnownProvider == AccountProvider.Google;
                _lastKnownProvider = AccountProvider.Unknown;
                bootstrapper.AcknowledgeSessionReset();
                if (wasGoogle)
                {
                    _channel.SetInfo(AccountErrorKeys.SessionExpired);
                }
            }
        }
    }
}
