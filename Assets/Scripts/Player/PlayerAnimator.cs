using AlienFarms.Animals;
using AlienFarms.Core;
using AlienFarms.Items;
using UnityEngine;

namespace AlienFarms.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerGrabber), typeof(PlayerIdentity))]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int CarryingHash = Animator.StringToHash("Carrying");
        private static readonly int StunnedHash = Animator.StringToHash("Stunned");
        private static readonly int ThrowHash = Animator.StringToHash("Throw");
        private static readonly int TackleHash = Animator.StringToHash("Tackle");

        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerGrabber _grabber;
        [SerializeField] private PlayerIdentity _identity;
        [SerializeField, Tooltip("One Animator per character variant under Visual.")]
        private Animator[] _animators;
        [SerializeField, Min(0f), Tooltip("Speed parameter damping in seconds.")]
        private float _speedDampTime = 0.08f;

        private Vector3 _lastPosition;

        private void OnEnable()
        {
            _lastPosition = transform.position;
            GameEvents.OnAnimalDropped += HandleAnimalDropped;
            GameEvents.OnBombArmed += HandleBombArmed;
            GameEvents.OnTackleResolved += HandleTackleResolved;
        }

        private void OnDisable()
        {
            GameEvents.OnAnimalDropped -= HandleAnimalDropped;
            GameEvents.OnBombArmed -= HandleBombArmed;
            GameEvents.OnTackleResolved -= HandleTackleResolved;
        }

        private void Update()
        {
            Vector3 position = transform.position;
            Vector3 displacement = position - _lastPosition;
            displacement.y = 0f;
            _lastPosition = position;

            if (_animators == null || _movement == null || _grabber == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            float speed = deltaTime > 0f ? displacement.magnitude / deltaTime : 0f;
            bool carrying = _grabber.IsHolding;
            bool stunned = _movement.IsStunned;

            for (int i = 0; i < _animators.Length; i++)
            {
                Animator animator = _animators[i];
                if (animator == null || !animator.isActiveAndEnabled)
                {
                    continue;
                }

                animator.SetFloat(SpeedHash, speed, _speedDampTime, deltaTime);
                animator.SetBool(CarryingHash, carrying);
                animator.SetBool(StunnedHash, stunned);
            }
        }

        private void HandleAnimalDropped(PlayerId playerId, Animal animal, DropReason reason)
        {
            if (reason == DropReason.Thrown)
            {
                SetTriggerForPlayer(playerId, ThrowHash);
            }
        }

        private void HandleBombArmed(PlayerId thrower, Bomb bomb)
        {
            SetTriggerForPlayer(thrower, ThrowHash);
        }

        private void HandleTackleResolved(PlayerId attacker, PlayerId victim, bool accepted)
        {
            if (accepted)
            {
                SetTriggerForPlayer(attacker, TackleHash);
            }
        }

        private void SetTriggerForPlayer(PlayerId playerId, int triggerHash)
        {
            if (playerId == PlayerId.None || _identity == null || _identity.Id != playerId || _animators == null)
            {
                return;
            }

            for (int i = 0; i < _animators.Length; i++)
            {
                Animator animator = _animators[i];
                if (animator != null && animator.isActiveAndEnabled)
                {
                    animator.SetTrigger(triggerHash);
                }
            }
        }

        private void OnValidate()
        {
            if (_movement == null || _grabber == null || _identity == null)
            {
                Debug.LogWarning($"[{nameof(PlayerAnimator)}] Assign the PlayerMovement, PlayerGrabber and PlayerIdentity references.", this);
            }

            if (_animators == null || _animators.Length == 0)
            {
                Debug.LogWarning($"[{nameof(PlayerAnimator)}] Assign one Animator per character variant.", this);
                return;
            }

            for (int i = 0; i < _animators.Length; i++)
            {
                if (_animators[i] == null)
                {
                    Debug.LogWarning($"[{nameof(PlayerAnimator)}] Animator at index {i} is missing.", this);
                }
            }
        }
    }
}
