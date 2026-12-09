using UnityEngine;

namespace AlienFarms.Animals
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animal))]
    public sealed class AnimalAnimator : MonoBehaviour
    {
        private const float MaxPlanarSpeed = 25f;
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int StateHash = Animator.StringToHash("State");

        [SerializeField] private Animal _animal;
        [SerializeField] private Animator _animator;
        [SerializeField, Min(0f), Tooltip("Speed parameter damping in seconds.")]
        private float _speedDampTime = 0.1f;

        private Vector3 _lastPosition;
        private AnimalState _lastState;

        private void OnEnable()
        {
            _lastPosition = transform.position;
            _lastState = _animal != null ? _animal.State : AnimalState.Inactive;
        }

        private void Update()
        {
            if (_animal == null)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector3 displacement = position - _lastPosition;
            displacement.y = 0f;
            AnimalState state = _animal.State;
            bool spawned = _lastState == AnimalState.Inactive && state != AnimalState.Inactive;
            _lastPosition = position;
            _lastState = state;

            if (_animator == null || !_animator.isActiveAndEnabled)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            float speed = deltaTime > 0f && !spawned
                ? Mathf.Min(displacement.magnitude / deltaTime, MaxPlanarSpeed)
                : 0f;

            _animator.SetFloat(SpeedHash, speed, _speedDampTime, deltaTime);
            _animator.SetInteger(StateHash, (int)state);
        }

        private void OnValidate()
        {
            if (_animal == null || _animator == null)
            {
                Debug.LogWarning($"[{nameof(AnimalAnimator)}] Assign the Animal and Animator references.", this);
            }
        }
    }
}
