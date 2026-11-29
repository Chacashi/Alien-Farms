using AlienFarms.Data;
using AlienFarms.Items;
using AlienFarms.Zones;
using UnityEngine;

namespace AlienFarms.Match
{
    [DefaultExecutionOrder(-1100)]
    [DisallowMultipleComponent]
    public sealed class MatchRulesBootstrap : MonoBehaviour
    {
        [SerializeField] private MatchSession _session;
        [SerializeField] private LobbyConfigCatalog _catalog;
        [SerializeField] private MatchManager _match;
        [SerializeField] private ObstacleField _obstacles;
        [SerializeField] private BombSpawner _bombs;

        private (int Map, int Mode)? _appliedRules;

        private void Awake()
        {
            if (TryGetMatchRules(out int mapIndex, out int modeIndex))
            {
                ApplyRules(mapIndex, modeIndex);
            }
        }

        public bool TryGetMatchRules(out int mapIndex, out int modeIndex)
        {
            mapIndex = modeIndex = 0;
            return _session != null && _session.TryGetMatchRules(out mapIndex, out modeIndex);
        }

        /// <summary>Restores the host's selection when joining directly into gameplay.</summary>
        public void ApplyReplicatedRules(int mapIndex, int modeIndex)
        {
            if (_session != null)
            {
                _session.SetMatchRules(mapIndex, modeIndex);
            }

            ApplyRules(mapIndex, modeIndex);
        }

        public static bool TryResolve(
            LobbyConfigCatalog catalog, int mapIndex, int modeIndex,
            out MatchMapDefinition map, out MatchModeDefinition mode)
        {
            map = catalog != null ? catalog.GetMap(mapIndex) : null;
            mode = catalog != null ? catalog.GetMode(modeIndex) : null;
            return map != null && map.Obstacles != null && mode != null && mode.Settings != null;
        }

        private void ApplyRules(int mapIndex, int modeIndex)
        {
            if (_appliedRules == (mapIndex, modeIndex))
            {
                return;
            }

            if (_match == null || _obstacles == null || _bombs == null
                || !TryResolve(_catalog, mapIndex, modeIndex, out MatchMapDefinition map, out MatchModeDefinition mode))
            {
                return;
            }

            _match.UseSettings(mode.Settings);
            _obstacles.UseSettings(map.Obstacles);
            _bombs.SetSpawningEnabled(mode.BombsEnabled);
            _appliedRules = (mapIndex, modeIndex);
        }

        private void OnValidate()
        {
            WarnIfMissing(_session, nameof(MatchSession));
            WarnIfMissing(_catalog, nameof(LobbyConfigCatalog));
            WarnIfMissing(_match, nameof(MatchManager));
            WarnIfMissing(_obstacles, nameof(ObstacleField));
            WarnIfMissing(_bombs, nameof(BombSpawner));
        }

        private void WarnIfMissing(Object reference, string referenceName)
        {
            if (reference == null)
            {
                Debug.LogWarning($"[{nameof(MatchRulesBootstrap)}] Missing {referenceName} on '{name}'.", this);
            }
        }
    }
}
