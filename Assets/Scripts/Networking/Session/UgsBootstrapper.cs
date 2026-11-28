using System;
using System.Threading.Tasks;
using AlienFarms.Core;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

namespace AlienFarms.Networking.Session
{
    /// <summary>
    /// Initializes Unity Gaming Services (environment from <c>NetworkSettings</c>, one Authentication profile per
    /// Multiplayer Play Mode instance, see <see cref="UgsProfileResolver"/>) and signs in anonymously. Idempotent:
    /// concurrent calls share the pending attempt and a signed-in player returns at once; after a failure the next call
    /// retries. Plain class owned by <see cref="OnlineSessionService"/>; the UGS services themselves are global.
    /// </summary>
    public sealed class UgsBootstrapper
    {
        // Authentication's own default profile name.
        private const string DefaultProfile = "default";

        private readonly string _environmentName;
        private readonly string _profile;
        private readonly IAuthenticationService _authenticationOverride;

        private Task<bool> _pending;

        public UgsBootstrapper(string environmentName, string profile)
        {
            _environmentName = string.IsNullOrWhiteSpace(environmentName) ? null : environmentName.Trim();
            _profile = profile;
        }

        internal UgsBootstrapper(IAuthenticationService authentication) : this(null, null)
        {
            _authenticationOverride = authentication ?? throw new ArgumentNullException(nameof(authentication));
        }

        /// <summary>Authentication profile used by this process (null = default profile).</summary>
        public string Profile => _profile;

        /// <summary>Error key (<see cref="OnlineSessionErrorKeys"/>) of the last failed attempt; null after a success.</summary>
        public string LastErrorKey { get; private set; }

        public bool SessionWasReset { get; private set; }

        internal void AcknowledgeSessionReset() => SessionWasReset = false;

        public bool IsSignedIn => Authentication != null && Authentication.IsSignedIn;

        /// <summary>Authentication service once the services are initialized (null before).</summary>
        public IAuthenticationService Authentication => _authenticationOverride ?? (UnityServices.State == ServicesInitializationState.Initialized
            ? AuthenticationService.Instance
            : null);

        /// <summary>Unity Authentication player id (null until signed in).</summary>
        public string PlayerId => IsSignedIn ? Authentication.PlayerId : null;

        /// <summary>
        /// Generated UGS player name ("Name#1234") once fetched after the sign-in; null when not signed in or the fetch
        /// failed. Authentication caches it, so a root recreated while signed in reads it again without a request.
        /// </summary>
        public string PlayerName
        {
            get
            {
                if (!IsSignedIn)
                {
                    return null;
                }

                string name = Authentication.PlayerName;
                return string.IsNullOrWhiteSpace(name) ? null : name;
            }
        }

        /// <summary>Profile for this process from its command line and the MPPM main-editor flag.</summary>
        public static string ResolveProcessProfile()
        {
            bool isMainEditor = true;
#if UNITY_EDITOR
            isMainEditor = Unity.Multiplayer.PlayMode.CurrentPlayer.IsMainEditor;
#endif
            return UgsProfileResolver.Resolve(Environment.GetCommandLineArgs(), isMainEditor);
        }

        /// <summary>Initializes the services if needed and signs in. True when signed in.</summary>
        public Task<bool> EnsureSignedInAsync()
        {
            if (IsSignedIn)
            {
                LastErrorKey = null;
                return Task.FromResult(true);
            }

            if (_pending == null || _pending.IsCompleted)
            {
                _pending = SignInAsync();
            }

            return _pending;
        }

        private async Task<bool> SignInAsync()
        {
            LastErrorKey = null;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    var options = new InitializationOptions();
                    if (_environmentName != null)
                    {
                        options.SetEnvironmentName(_environmentName);
                    }

                    if (_profile != null)
                    {
                        options.SetProfile(_profile);
                    }

                    await UnityServices.InitializeAsync(options);
                }

                IAuthenticationService auth = AuthenticationService.Instance;
                if (auth == null)
                {
                    return Fail(OnlineSessionErrorKeys.ServicesUnavailable, "Authentication service is not available.");
                }

                // Services initialized earlier (another play session without domain reload) may use another profile.
                string expectedProfile = _profile ?? DefaultProfile;
                if (!auth.IsSignedIn && !string.Equals(auth.Profile, expectedProfile, StringComparison.Ordinal))
                {
                    auth.SwitchProfile(expectedProfile);
                }

                if (!auth.IsSignedIn)
                {
                    await SignInAnonymouslyAsync(auth);
                }

                await FetchPlayerNameAsync(auth);
                Debug.Log($"[{nameof(UgsBootstrapper)}] Signed in as {auth.PlayerId} '{auth.PlayerName}' (profile '{auth.Profile}', environment '{_environmentName ?? "default"}').");
                return true;
            }
            catch (Exception exception)
            {
                string key = OnlineSessionErrorMapper.FromException(exception, OnlineSessionErrorKeys.SignInFailed) ?? OnlineSessionErrorKeys.SignInFailed;
                return Fail(key, exception.GetType().Name);
            }
        }

        internal async Task SignInAnonymouslyAsync(IAuthenticationService auth)
        {
            try
            {
                await auth.SignInAnonymouslyAsync();
            }
            catch (AuthenticationException exception) when (exception.ErrorCode == AuthenticationErrorCodes.InvalidSessionToken)
            {
                auth.ClearSessionToken();
                SessionWasReset = true;
                await auth.SignInAnonymouslyAsync();
            }
        }

        public Task<string> UpdatePlayerNameAsync(string name)
        {
            IAuthenticationService auth = Authentication;
            if (auth == null || !auth.IsSignedIn)
            {
                throw new InvalidOperationException("Updating a UGS name requires signing in.");
            }

            return auth.UpdatePlayerNameAsync(name);
        }

        public Task RefreshPlayerNameAsync() => IsSignedIn
            ? FetchPlayerNameAsync(Authentication, force: true)
            : Task.CompletedTask;

        // A missing name never fails the sign-in: the service falls back to the serialized name.
        private static async Task FetchPlayerNameAsync(IAuthenticationService auth, bool force = false)
        {
            if (!force && !string.IsNullOrWhiteSpace(auth.PlayerName))
            {
                return;
            }

            try
            {
                await auth.GetPlayerNameAsync(true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[{nameof(UgsBootstrapper)}] Could not get the UGS player name: {exception.GetType().Name}");
            }
        }

        private bool Fail(string errorKey, string message)
        {
            LastErrorKey = errorKey;
            Debug.LogWarning($"[{nameof(UgsBootstrapper)}] Sign-in failed ({errorKey}): {message}");
            return false;
        }
    }
}
