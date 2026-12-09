using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Input
{
    /// <summary>
    /// Pause for one player: pressing this player's Pause button (Escape / Start) raises
    /// <see cref="GameEvents.OnPauseRequested"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerPauseInput : MonoBehaviour
    {
        [Header("References")]
        [SerializeField, Tooltip("Input source for this player (Pause pressed state).")]
        private PlayerInputHandler _input;

        [SerializeField, Tooltip("Identity used as payload for global events.")]
        private PlayerIdentity _identity;

        private void Awake()
        {
            if (_input == null || _identity == null)
            {
                Debug.LogError($"[{nameof(PlayerPauseInput)}] Missing input handler or identity on '{name}'; pause disabled.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            // WasPressedThisFrame (not edge detection on IsPressed): the Pause action has initialStateCheck off,
            // so returning from the menu with Start still held does not re-pause.
            if (_input.WasPausePressedThisFrame)
            {
                GameEvents.RaisePauseRequested(_identity.Id);
            }
        }

        private void OnValidate()
        {
            if (_input == null)
            {
                TryGetComponent(out _input);
            }

            if (_identity == null)
            {
                TryGetComponent(out _identity);
            }
        }
    }
}
