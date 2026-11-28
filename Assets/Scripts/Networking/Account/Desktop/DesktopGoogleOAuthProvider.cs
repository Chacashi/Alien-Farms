using System;
using System.Threading;
using System.Threading.Tasks;
using AlienFarms.Core;
using AlienFarms.Data;
using UnityEngine;

namespace AlienFarms.Networking.Account.Desktop
{
    public sealed class DesktopGoogleOAuthProvider : IGoogleIdTokenProvider
    {
        private readonly GoogleAuthSettings _settings;
        private readonly ISystemBrowser _browser;
        private readonly GoogleTokenClient _tokenClient = new GoogleTokenClient();
        private CancellationTokenSource _activeRequest;
        private bool _disposed;

        public DesktopGoogleOAuthProvider(GoogleAuthSettings settings, ISystemBrowser browser)
        {
            _settings = settings;
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
        }

        public bool IsSupported => true;

        // Called on Unity's main thread. The loopback listener performs its own asynchronous socket work.
        public async Task<GoogleIdTokenResult> RequestIdTokenAsync(CancellationToken cancellationToken)
        {
            if (_disposed || cancellationToken.IsCancellationRequested)
            {
                return new GoogleIdTokenResult(GoogleIdTokenOutcome.Cancelled);
            }

            if (_settings == null || !_settings.IsConfigured ||
                !IsHttps(_settings.AuthorizationEndpoint) || !IsHttps(_settings.TokenEndpoint))
            {
                return Failure(AccountErrorKeys.NotConfigured);
            }

            if (_activeRequest != null)
            {
                return Failure(AccountErrorKeys.Busy);
            }

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.TimeoutSeconds));
            using var request = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            _activeRequest = request;
            try
            {
                string verifier = OAuthPkce.CreateVerifier();
                string state = OAuthPkce.CreateState();
                string redirectUri;
                LoopbackCallback callback;
                using (var listener = new LoopbackRedirectListener())
                {
                    int port = listener.Start();
                    redirectUri = FormattableString.Invariant($"http://127.0.0.1:{port}/");
                    string url = GoogleAuthorizationUrlBuilder.Build(_settings.AuthorizationEndpoint, _settings.ClientId,
                        redirectUri, _settings.Scopes, _settings.Prompt, OAuthPkce.ChallengeS256(verifier), state);
                    request.Token.ThrowIfCancellationRequested();
                    try
                    {
                        _browser.Open(url);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning($"[{nameof(DesktopGoogleOAuthProvider)}] Browser launch failed: {exception.GetType().Name}");
                        return Failure(AccountErrorKeys.BrowserFailed);
                    }

                    callback = await listener.WaitForCallbackAsync(_settings.BrowserSuccessHtml,
                        _settings.BrowserFailureHtml, request.Token, state);
                }

                request.Token.ThrowIfCancellationRequested();
                if (!string.Equals(state, callback.State, StringComparison.Ordinal))
                {
                    return Failure(AccountErrorKeys.GoogleFailed);
                }

                if (callback.Error == "access_denied")
                {
                    return Failure(AccountErrorKeys.Denied);
                }

                if (!string.IsNullOrEmpty(callback.Error) || string.IsNullOrEmpty(callback.Code))
                {
                    return Failure(AccountErrorKeys.GoogleFailed);
                }

                string idToken = await _tokenClient.ExchangeAsync(_settings, callback.Code, redirectUri, verifier, request.Token);
                return string.IsNullOrWhiteSpace(idToken)
                    ? Failure(AccountErrorKeys.GoogleFailed)
                    : new GoogleIdTokenResult(GoogleIdTokenOutcome.Success, idToken);
            }
            catch (Exception) when (request.IsCancellationRequested)
            {
                return _disposed || cancellationToken.IsCancellationRequested
                    ? new GoogleIdTokenResult(GoogleIdTokenOutcome.Cancelled)
                    : new GoogleIdTokenResult(GoogleIdTokenOutcome.TimedOut, errorKey: AccountErrorKeys.Timeout);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[{nameof(DesktopGoogleOAuthProvider)}] Google sign-in failed: {exception.GetType().Name}");
                return Failure(AccountErrorKeys.GoogleFailed);
            }
            finally
            {
                _activeRequest = null;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _activeRequest?.Cancel();
        }

        private static GoogleIdTokenResult Failure(string errorKey) =>
            new GoogleIdTokenResult(GoogleIdTokenOutcome.Failed, errorKey: errorKey);

        private static bool IsHttps(string endpoint) =>
            Uri.TryCreate(endpoint, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps;
    }
}
