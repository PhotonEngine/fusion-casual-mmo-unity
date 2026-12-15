using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Ability that allows players to place effects in the game world with visual targeting.
    /// Provides a top-down targeting view and allows for precise placement of effects within a maximum distance.
    /// </summary>
    public class SpawnEffectAbility : Ability
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Visual indicator shown during effect placement")]
        private GameObject _targetingObject;
        [SerializeField, Tooltip("Network-synchronized effect prefab to spawn")]
        private NetworkObject _spawnEffectPrefab;
        [SerializeField, Tooltip("Maximum distance from the player where the effect can be placed")]
        private float _maxDistanceFromPlayer = 15f;
        [SerializeField, Tooltip("Sensitivity of the targeting pointer movement")]
        private float _pointerSensitivity = 0.3f;
        [SerializeField, Tooltip("Layer mask for valid effect placement surfaces")]
        private LayerMask _placementLayer;
        [SerializeField, Tooltip("Movement speed while placing the effect")]
        private float _playerSpeed = 2f;
        [SerializeField, Tooltip("Rotation speed while placing the effect")]
        private float _playerRotationSpeed = 8f;
        [SerializeField, Tooltip("Sound played when entering effect placement mode")]
        private AudioSetup _activationSound;
        [SerializeField, Tooltip("Sound played when canceling effect placement")]
        private AudioSetup _cancelSound;

        private Vector3 _currentOffset;
        private Quaternion _abilityRotation;
        private Vector3 _autoPlaceTarget;

        private Vector2 _lookRotation;
        private Vector2 _targetLookRotation;

        private Vector3 _currentRenderOffset;

        // PUBLIC METHODS

        public void RequestAutoPlace(Vector3 worldTarget)
        {
            _autoPlaceTarget = worldTarget;
        }

        // Ability INTERFACE

        protected override void OnInitialize()
        {
            base.OnInitialize();

            _targetingObject.SetActive(false);
        }

        protected override void OnEnterState()
        {
            base.OnEnterState();

            // Reset placement state
            _currentOffset = Vector3.zero;
            _currentRenderOffset = Vector3.zero;
            _autoPlaceTarget = default;
            _abilityRotation = Quaternion.Euler(0f, Owner.Input.CurrentInput.LookRotation.y, 0f);

            _targetingObject.transform.position = Owner.KCC.Position;
            _targetingObject.SetActive(true);

            // Set up top-down camera view
            _lookRotation = Owner.Input.CurrentInput.LookRotation;
            _targetLookRotation = _lookRotation;
            _targetLookRotation.x = 50f; // Fixed top-down angle
        }

        protected override void OnFixedUpdate()
        {
            base.OnFixedUpdate();

            UpdatePlayerPosition();
            UpdateEffectPosition();

            if (_autoPlaceTarget != default)
            {
                var offset = _autoPlaceTarget - Owner.KCC.Position;
                offset.y = 0f;
                _currentOffset = Vector3.ClampMagnitude(offset, _maxDistanceFromPlayer);
                _autoPlaceTarget = default;

                PlaceEffect();
                return;
            }

            // Handle effect placement confirmation
            if (Owner.Input.CurrentInput.AbilityIndex == 0)
            {
                PlaceEffect();
            }
            else if (Owner.Input.CurrentInput.AbilityIndex == 1)
            {
                // Handle ability cancellation
                Machine.ForceDeactivateState(StateId);

                Owner.PlaySoundEffect(_cancelSound);

                // Clear cooldown, ability will be available right away again
                SetCooldown(0f);
            }
        }

        protected override void OnExitState()
        {
            base.OnExitState();

            _targetingObject.SetActive(false);
        }

        protected override void OnEnterStateRender()
        {
            base.OnEnterStateRender();

            Owner.PlaySoundEffect(_activationSound);
        }

        protected override void OnRender()
        {
            base.OnRender();

            if (HasStateAuthority == false)
                return;

            // Smoothly update targeting object position and rotation
            _currentRenderOffset = Vector3.Lerp(_currentRenderOffset, _currentOffset, Time.deltaTime * 30f);
            _targetingObject.transform.SetPositionAndRotation(Owner.KCC.Position + _currentRenderOffset, _abilityRotation * Quaternion.Euler(90f, 0f, 0f));

            // Smoothly transition to top-down camera view
            _lookRotation = Vector2.Lerp(_lookRotation, _targetLookRotation, Time.deltaTime * 8f);
            Owner.Input.OverrideLookRotation(_lookRotation);
        }

        // PRIVATE METHODS

        /// <summary>
        /// Spawns the effect at the current targeting offset and ends the ability.
        /// </summary>
        private void PlaceEffect()
        {
            var effectPosition = Owner.KCC.Position + _currentOffset;

            // Snap effect to ground using raycast
            if (Runner.GetPhysicsScene().Raycast(effectPosition + Vector3.up * 4f, Vector3.down, out RaycastHit hitInfo, 8f, _placementLayer))
            {
                effectPosition = hitInfo.point;
            }

            Runner.Spawn(_spawnEffectPrefab, effectPosition);

            Owner.CameraShake.PlayShake(0.5f, 1.2f);

            Machine.ForceDeactivateState(StateId);
        }

        /// <summary>
        /// Updates player movement and rotation during effect placement
        /// </summary>
        private void UpdatePlayerPosition()
        {
            var input = Owner.Input.CurrentInput;
            var desires = Owner.Desires;

            var moveDirection = input.GetMoveDirection();

            // Smoothly rotate player towards movement direction
            if (moveDirection != Vector3.zero)
            {
                var currentRotation = Owner.KCC.TransformRotation;
                var targetRotation = Quaternion.LookRotation(moveDirection);
                desires.Rotation = Quaternion.Lerp(currentRotation, targetRotation, _playerRotationSpeed * Runner.DeltaTime);
            }

            desires.MoveVelocity = moveDirection * _playerSpeed;
        }

        /// <summary>
        /// Updates the effect placement position based on player input
        /// </summary>
        private void UpdateEffectPosition()
        {
            // Calculate desired position change from input
            var desiredChange = _abilityRotation * (Owner.Input.CurrentInput.LookPointerDelta.X0Y() * _pointerSensitivity);
            var desiredDirection = _currentOffset + desiredChange;

            float distance = 0f;
            if (desiredDirection != Vector3.zero)
            {
                distance = desiredDirection.magnitude;
                desiredDirection /= distance;
            }

            // Clamp effect distance
            _currentOffset = desiredDirection * Mathf.Min(distance, _maxDistanceFromPlayer);;
        }
    }
}
