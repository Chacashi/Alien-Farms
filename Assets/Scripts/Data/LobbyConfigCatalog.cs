using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "LobbyConfigCatalog", menuName = "Alien Farms/Match/Lobby Config Catalog")]
    public sealed class LobbyConfigCatalog : ScriptableObject
    {
        [SerializeField] private MatchMapDefinition[] _maps = Array.Empty<MatchMapDefinition>();
        [SerializeField] private MatchModeDefinition[] _modes = Array.Empty<MatchModeDefinition>();
        [SerializeField, Min(0)] private int _defaultMap;
        [SerializeField, Min(0)] private int _defaultMode;
        [SerializeField, Min(2)] private int _minPlayers = 2;

        public int MapCount => _maps?.Length ?? 0;
        public int ModeCount => _modes?.Length ?? 0;
        public MatchMapDefinition GetMap(int index) => (uint)index < (uint)MapCount ? _maps[index] : null;
        public MatchModeDefinition GetMode(int index) => (uint)index < (uint)ModeCount ? _modes[index] : null;

        public int IndexOfMap(string id)
        {
            for (int i = 0; i < MapCount; i++)
            {
                if (_maps[i] != null && _maps[i].Id == id && !string.IsNullOrEmpty(id))
                {
                    return i;
                }
            }

            return -1;
        }

        public int IndexOfMode(string id)
        {
            for (int i = 0; i < ModeCount; i++)
            {
                if (_modes[i] != null && _modes[i].Id == id && !string.IsNullOrEmpty(id))
                {
                    return i;
                }
            }

            return -1;
        }

        public int ClampMap(int index) => GetMap(index) != null ? index : Mathf.Clamp(_defaultMap, 0, Mathf.Max(0, MapCount - 1));
        public int ClampMode(int index) => GetMode(index) != null ? index : Mathf.Clamp(_defaultMode, 0, Mathf.Max(0, ModeCount - 1));

        public (int Min, int Max) MaxPlayersRange(int capacity)
        {
            int max = Mathf.Max(2, capacity);
            return (Mathf.Clamp(_minPlayers, 2, max), max);
        }

        private void OnValidate()
        {
            _defaultMap = Mathf.Clamp(_defaultMap, 0, Mathf.Max(0, MapCount - 1));
            _defaultMode = Mathf.Clamp(_defaultMode, 0, Mathf.Max(0, ModeCount - 1));
            _minPlayers = Mathf.Max(2, _minPlayers);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            ObstacleLayoutSettings referenceLayout = null;
            for (int i = 0; i < MapCount; i++)
            {
                MatchMapDefinition map = GetMap(i);
                ValidateId(map != null ? map.Id : null, "Map", i, ids);
                if (map == null || map.Obstacles == null)
                {
                    Debug.LogWarning($"[{nameof(LobbyConfigCatalog)}] Map {i} needs obstacle settings.", this);
                    continue;
                }

                if (referenceLayout == null)
                {
                    referenceLayout = map.Obstacles;
                }
                else if (!HaveSameVariantTable(referenceLayout.Variants, map.Obstacles.Variants))
                {
                    Debug.LogWarning($"[{nameof(LobbyConfigCatalog)}] Map '{map.Id}' must use the same obstacle variants in the same order.", this);
                }
            }

            ids.Clear();
            for (int i = 0; i < ModeCount; i++)
            {
                MatchModeDefinition mode = GetMode(i);
                ValidateId(mode != null ? mode.Id : null, "Mode", i, ids);
                if (mode == null || mode.Settings == null)
                {
                    Debug.LogWarning($"[{nameof(LobbyConfigCatalog)}] Mode {i} needs match settings.", this);
                }
            }
        }

        private void ValidateId(string id, string kind, int index, HashSet<string> ids)
        {
            if (!IsValidId(id))
            {
                Debug.LogWarning($"[{nameof(LobbyConfigCatalog)}] {kind} {index} needs an ID matching [a-z0-9_] (1–16 characters).", this);
            }
            else if (!ids.Add(id))
            {
                Debug.LogWarning($"[{nameof(LobbyConfigCatalog)}] Duplicate {kind.ToLowerInvariant()} ID '{id}'.", this);
            }
        }

        private static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 16)
            {
                return false;
            }

            foreach (char character in id)
            {
                if (!(character >= 'a' && character <= 'z' || character >= '0' && character <= '9' || character == '_'))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HaveSameVariantTable(IReadOnlyList<ObstacleWeightEntry> left, IReadOnlyList<ObstacleWeightEntry> right)
        {
            int count = left?.Count ?? 0;
            if (count != (right?.Count ?? 0))
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                if (left[i].Variant != right[i].Variant)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
