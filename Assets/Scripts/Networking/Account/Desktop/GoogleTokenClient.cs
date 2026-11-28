using System;
using System.Threading;
using System.Threading.Tasks;
using AlienFarms.Data;
using UnityEngine;
using UnityEngine.Networking;

namespace AlienFarms.Networking.Account.Desktop
{
    public sealed class GoogleTokenClient
    {
        public async Task<string> ExchangeAsync(GoogleAuthSettings settings, string code, string redirectUri,
            string verifier, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SynchronizationContext mainThread = SynchronizationContext.Current
                ?? throw new InvalidOperationException("Google token exchange requires Unity's main thread.");
            string body = GoogleTokenRequestBuilder.Build(code, settings.ClientId, settings.ClientSecret.Value,
                redirectUri, verifier);
            using var request = UnityWebRequest.Post(settings.TokenEndpoint, body, "application/x-www-form-urlencoded");
            request.timeout = settings.TokenRequestTimeoutSeconds;
            request.redirectLimit = 0;
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            bool finished = false;
            // Post asynchronously so disposing the registration never waits on the Unity thread.
            using var abortOnCancel = cancellationToken.Register(() => mainThread.Post(_ =>
            {
                if (!finished && !operation.isDone)
                {
                    request.Abort();
                }
            }, null));

            try
            {
                await operation;
                cancellationToken.ThrowIfCancellationRequested();
                string responseBody = request.downloadHandler.text;
                var response = string.IsNullOrEmpty(responseBody)
                    ? null
                    : JsonUtility.FromJson<GoogleTokenResponse>(responseBody);
                if (request.result != UnityWebRequest.Result.Success || !string.IsNullOrEmpty(response?.Error) ||
                    string.IsNullOrWhiteSpace(response?.IdToken))
                {
                    Debug.LogWarning($"[{nameof(GoogleTokenClient)}] HTTP {request.responseCode}, Google error: {SafeErrorCode(response?.Error)}");
                    return null;
                }

                return response.IdToken;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                Debug.LogWarning($"[{nameof(GoogleTokenClient)}] HTTP {request.responseCode}, {exception.GetType().Name}");
                return null;
            }
            finally
            {
                finished = true;
            }
        }

        private static string SafeErrorCode(string error) => error switch
        {
            "invalid_request" or "invalid_client" or "invalid_grant" or "unauthorized_client" or
            "unsupported_grant_type" or "invalid_scope" or "access_denied" or "server_error" or
            "temporarily_unavailable" => error,
            null or "" => "none",
            _ => "unknown"
        };
    }
}
