using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "GoogleOAuthClientSecret", menuName = "Alien Farms/Networking/Google OAuth Client Secret")]
    public sealed class GoogleOAuthClientSecret : ScriptableObject
    {
        [SerializeField] private string _value;

        public string Value => _value;
    }
}
