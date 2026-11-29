using System;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    /// <summary>
    /// Runtime-only ScriptableObject that carries the players' choices (devices, scheme, character) from the
    /// MainMenu to the gameplay scene. Nothing is serialized: data written during a previous play session is
    /// discarded through a generation counter bumped on every play start (works without domain reload).
    /// Online, <see cref="Mode"/> is <see cref="GameMode.Online"/> (characters are picked in the online room, server side).
    /// </summary>
    [CreateAssetMenu(fileName = "MatchSession", menuName = "Alien Farms/Match Session (Runtime)")]
    public sealed class MatchSession : ScriptableObject
    {
        public const int RequiredPlayers = SessionData.MaxPlayers;

        private static int s_generation;

        [NonSerialized] private readonly SessionData _data = new SessionData();
        [NonSerialized] private int _generation = -1;
        [NonSerialized] private GameMode _mode = GameMode.Local;
        [NonSerialized] private bool _returnToOnlineMenu;

        [NonSerialized] private OnlineLobbyConfig? _matchRules;

        /// <summary>Both players have a slot written during this play session.</summary>
        public bool IsReady => IsCurrent && _data.IsComplete(RequiredPlayers);

        /// <summary>How the gameplay scene must be driven. Local unless set during this play session.</summary>
        public GameMode Mode => IsCurrent ? _mode : GameMode.Local;

        /// <summary>
        /// True when the next MainMenu must open on the online panel (an online match ended). Read and cleared by
        /// <see cref="ConsumeReturnToOnlineMenu"/>; <see cref="Clear"/> also drops it.
        /// </summary>
        public bool ReturnToOnlineMenu => IsCurrent && _returnToOnlineMenu;

        private bool IsCurrent => _generation == s_generation;

        private void OnEnable()
        {
            // Nothing references this asset between scene loads while its data is in flight: keep it in memory.
            hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }

        public void SetSlot(SessionSlot slot)
        {
            EnsureCurrent();
            _data.Set(slot);
        }

        public void SetMode(GameMode mode)
        {
            EnsureCurrent();
            _mode = mode;
        }

        /// <summary>Online match exit: asks the next MainMenu to open on the online hub. Call after <see cref="Clear"/>.</summary>
        public void RequestReturnToOnlineMenu()
        {
            EnsureCurrent();
            _returnToOnlineMenu = true;
        }

        /// <summary>Returns <see cref="ReturnToOnlineMenu"/> and clears it (one menu load only).</summary>
        public bool ConsumeReturnToOnlineMenu()
        {
            bool value = ReturnToOnlineMenu;
            _returnToOnlineMenu = false;
            return value;
        }

        public bool TryGetSlot(PlayerId id, out SessionSlot slot)
        {
            if (!IsCurrent)
            {
                slot = default;
                return false;
            }

            return _data.TryGet(id, out slot);
        }

        public void SetMatchRules(int mapIndex, int modeIndex)
        {
            EnsureCurrent();
            _matchRules = new OnlineLobbyConfig(mapIndex, modeIndex);
        }

        public bool TryGetMatchRules(out int mapIndex, out int modeIndex)
        {
            OnlineLobbyConfig? rules = IsCurrent ? _matchRules : null;
            OnlineLobbyConfig config = rules.GetValueOrDefault();
            mapIndex = config.MapIndex;
            modeIndex = config.ModeIndex;
            return rules.HasValue;
        }

        public void ClearMatchRules()
        {
            EnsureCurrent();
            _matchRules = null;
        }

        public void Clear()
        {
            _data.Clear();
            _matchRules = null;
            _mode = GameMode.Local;
            _returnToOnlineMenu = false;
            _generation = s_generation;
        }

        private void EnsureCurrent()
        {
            if (!IsCurrent)
            {
                Clear();
            }
        }

        // Enter Play Mode without domain reload keeps this asset loaded: invalidate data from the previous session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_generation++;
        }
    }
}
