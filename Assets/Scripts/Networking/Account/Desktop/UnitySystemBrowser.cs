using UnityEngine;

namespace AlienFarms.Networking.Account.Desktop
{
    public sealed class UnitySystemBrowser : ISystemBrowser
    {
        public void Open(string url) => Application.OpenURL(url);
    }
}
