using System;

namespace AlienFarms.Networking.Account.Desktop
{
    public static class GoogleAuthorizationUrlBuilder
    {
        public static string Build(string endpoint, string clientId, string redirectUri, string scopes,
            string prompt, string challenge, string state)
        {
            var url = new UriBuilder(endpoint);
            string query = url.Query.TrimStart('?');
            url.Query = (query.Length == 0 ? string.Empty : query + "&") +
                        "response_type=code&code_challenge_method=S256" +
                        "&client_id=" + Uri.EscapeDataString(clientId) +
                        "&redirect_uri=" + Uri.EscapeDataString(redirectUri) +
                        "&scope=" + Uri.EscapeDataString(scopes) +
                        "&code_challenge=" + Uri.EscapeDataString(challenge) +
                        "&state=" + Uri.EscapeDataString(state);
            if (!string.IsNullOrEmpty(prompt))
            {
                url.Query = url.Query.TrimStart('?') + "&prompt=" + Uri.EscapeDataString(prompt);
            }

            return url.Uri.AbsoluteUri;
        }
    }
}
