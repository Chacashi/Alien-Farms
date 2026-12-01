using System;
using System.Collections.Generic;
using AlienFarms.Data;
using UnityEngine;

namespace AlienFarms.Match
{
    [DisallowMultipleComponent]
    public sealed class MapDressingSwitcher : MonoBehaviour
    {
        [Header("Map decorations")]
        [SerializeField, Tooltip("Assign one entry per map with its decoration roots placed in the scene.")]
        private MapDressing[] _dressings = Array.Empty<MapDressing>();

        public void Apply(MatchMapDefinition map)
        {
            if (map == null || _dressings == null)
            {
                return;
            }

            foreach (MapDressing dressing in _dressings)
            {
                if (dressing?.Roots == null)
                {
                    continue;
                }

                bool active = dressing.Map == map;
                foreach (GameObject root in dressing.Roots)
                {
                    if (root != null)
                    {
                        root.SetActive(active);
                    }
                }
            }
        }

        private void OnValidate()
        {
            if (_dressings == null)
            {
                return;
            }

            var maps = new HashSet<MatchMapDefinition>();
            for (int i = 0; i < _dressings.Length; i++)
            {
                MapDressing dressing = _dressings[i];
                if (dressing?.Map == null)
                {
                    Debug.LogWarning($"[{nameof(MapDressingSwitcher)}] Dressing {i} has no map.", this);
                }
                else if (!maps.Add(dressing.Map))
                {
                    Debug.LogWarning($"[{nameof(MapDressingSwitcher)}] Dressing {i} repeats an assigned map.", this);
                }

                if (dressing?.Roots == null)
                {
                    Debug.LogWarning($"[{nameof(MapDressingSwitcher)}] Dressing {i} has no roots array.", this);
                    continue;
                }

                for (int j = 0; j < dressing.Roots.Length; j++)
                {
                    if (dressing.Roots[j] == null)
                    {
                        Debug.LogWarning($"[{nameof(MapDressingSwitcher)}] Dressing {i} is missing root {j}.", this);
                    }
                }
            }
        }
    }
}
