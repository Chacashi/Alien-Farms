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
        [Header("Rule selection")]
        [SerializeField, Tooltip("Session carrying the online lobby's selected rules.")] private MatchSession _session;
        [SerializeField, Tooltip("Catalog resolving the replicated map and mode indices.")] private LobbyConfigCatalog _catalog;

        [Header("Gameplay targets")]
        [SerializeField, Tooltip("Receives the selected mode's match settings.")] private MatchManager _match;
        [SerializeField, Tooltip("Receives the selected map's obstacle layout.")] private ObstacleField _obstacles;
        [SerializeField, Tooltip("Enables scheduled bomb spawns according to the selected mode.")] private BombSpawner _bombs;
        [SerializeField, Tooltip("Optional switcher for the selected map's decoration roots.")] private MapDressingSwitcher _dressing;

        private (int Map, int Mode)? _appliedRules;

        private void Awake()
        {
            if (_session != null && _session.TryGetMatchRules(out int mapIndex, out int modeIndex))
            {
                ApplyRules(mapIndex, modeIndex);
            }
        }

        public bool TryGetAppliedRules(out int mapIndex, out int modeIndex)
        {
            (mapIndex, modeIndex) = _appliedRules.GetValueOrDefault();
            return _appliedRules.HasValue;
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
            if (_match.Settings == mode.Settings && _obstacles.Settings == map.Obstacles)
            {
                _bombs.SetSpawningEnabled(mode.BombsEnabled);
                _appliedRules = (mapIndex, modeIndex);
                if (_dressing != null)
                {
                    _dressing.Apply(map);
                }
            }
            else
            {
                _appliedRules = null;
            }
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
