using AlienFarms.Data;

namespace AlienFarms.Networking.Account
{
    public static class GoogleIdTokenProviderFactory
    {
        public static IGoogleIdTokenProvider Create(GoogleAuthSettings settings)
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            return new Desktop.DesktopGoogleOAuthProvider(settings, new Desktop.UnitySystemBrowser());
#else
            return new UnsupportedGoogleIdTokenProvider();
#endif
        }
    }
}
