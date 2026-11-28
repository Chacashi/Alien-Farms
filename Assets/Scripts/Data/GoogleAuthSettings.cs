using System;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "GoogleAuthSettings", menuName = "Alien Farms/Networking/Google Auth Settings")]
    public sealed class GoogleAuthSettings : ScriptableObject
    {
        [SerializeField] private string _clientId;
        [SerializeField] private GoogleOAuthClientSecret _clientSecret;
        [SerializeField] private string _scopes = "openid email profile";
        [SerializeField] private string _authorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
        [SerializeField] private string _tokenEndpoint = "https://oauth2.googleapis.com/token";
        [SerializeField] private string _prompt = "select_account";
        [SerializeField, Min(30)] private int _timeoutSeconds = 180;
        [SerializeField, Min(5)] private int _tokenRequestTimeoutSeconds = 15;
        [SerializeField, TextArea] private string _browserSuccessHtml =
            "<!doctype html><meta charset=\"utf-8\"><title>Alien Farms</title><p>Puedes cerrar esta pestaña y volver al juego.</p><p>You can close this tab and return to the game.</p>";
        [SerializeField, TextArea] private string _browserFailureHtml =
            "<!doctype html><meta charset=\"utf-8\"><title>Alien Farms</title><p>No se completó el inicio de sesión. Vuelve al juego.</p><p>Sign-in did not complete. Return to the game.</p>";

        public string ClientId => _clientId;
        public GoogleOAuthClientSecret ClientSecret => _clientSecret;
        public string Scopes => _scopes;
        public string AuthorizationEndpoint => _authorizationEndpoint;
        public string TokenEndpoint => _tokenEndpoint;
        public string Prompt => _prompt;
        public int TimeoutSeconds => _timeoutSeconds;
        public int TokenRequestTimeoutSeconds => _tokenRequestTimeoutSeconds;
        public string BrowserSuccessHtml => _browserSuccessHtml;
        public string BrowserFailureHtml => _browserFailureHtml;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(_clientId) &&
                                    _clientSecret != null && !string.IsNullOrWhiteSpace(_clientSecret.Value);

        private void OnValidate()
        {
            if (!string.IsNullOrWhiteSpace(_clientId) &&
                !_clientId.EndsWith(".apps.googleusercontent.com", StringComparison.Ordinal))
            {
                Debug.LogWarning("Google Auth Settings requires a Google OAuth desktop client ID.", this);
            }

            if (!IsHttps(_authorizationEndpoint) || !IsHttps(_tokenEndpoint))
            {
                Debug.LogWarning("Google OAuth endpoints must use HTTPS.", this);
            }
        }

        private static bool IsHttps(string endpoint) =>
            Uri.TryCreate(endpoint, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps;
    }
}
