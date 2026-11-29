using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "MatchMapDefinition", menuName = "Alien Farms/Match/Map Definition")]
    public sealed class MatchMapDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Stable ID: up to 16 lowercase ASCII letters, digits or underscores.")]
        private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField] private ObstacleLayoutSettings _obstacles;

        public string Id => _id;
        public string NameKey => _nameKey;
        public ObstacleLayoutSettings Obstacles => _obstacles;
    }
}
