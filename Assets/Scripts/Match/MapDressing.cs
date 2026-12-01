using System;
using AlienFarms.Data;
using UnityEngine;

namespace AlienFarms.Match
{
    [Serializable]
    public sealed class MapDressing
    {
        [SerializeField, Tooltip("Map that uses these decoration roots.")]
        private MatchMapDefinition _map;

        [SerializeField, Tooltip("Scene roots containing decorations for this map.")]
        private GameObject[] _roots = Array.Empty<GameObject>();

        public MatchMapDefinition Map => _map;
        public GameObject[] Roots => _roots;
    }
}
