using System;
using UnityEngine;

namespace AlienFarms.Networking.Account.Desktop
{
    [Serializable]
    internal sealed class GoogleTokenResponse
    {
        // Google sends these JSON field names verbatim.
        [SerializeField] private string id_token = null;
        [SerializeField] private string error = null;

        public string IdToken => id_token;
        public string Error => error;
    }
}
