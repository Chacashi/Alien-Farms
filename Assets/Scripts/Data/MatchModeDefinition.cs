using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "MatchModeDefinition", menuName = "Alien Farms/Match/Mode Definition")]
    public sealed class MatchModeDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Stable ID: up to 16 lowercase ASCII letters, digits or underscores.")]
        private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField] private MatchSettings _settings;
        [SerializeField] private bool _bombsEnabled = true;

        public string Id => _id;
        public string NameKey => _nameKey;
        public MatchSettings Settings => _settings;
        public bool BombsEnabled => _bombsEnabled;
    }
}
