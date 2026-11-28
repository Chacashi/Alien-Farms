using System;

namespace AlienFarms.Networking.Account.Desktop
{
    public static class GoogleTokenRequestBuilder
    {
        public static string Build(string code, string clientId, string clientSecret, string redirectUri, string verifier) =>
            "grant_type=authorization_code" +
            "&code=" + Uri.EscapeDataString(code) +
            "&client_id=" + Uri.EscapeDataString(clientId) +
            "&client_secret=" + Uri.EscapeDataString(clientSecret) +
            "&redirect_uri=" + Uri.EscapeDataString(redirectUri) +
            "&code_verifier=" + Uri.EscapeDataString(verifier);
    }
}
