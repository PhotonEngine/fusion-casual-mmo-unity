using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles player movement and rotation in the default locomotion state.
    /// </summary>
    public class LocomotionState : PlayerStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Base movement speed when walking")]
        private float _walkSpeed = 2f;
        [SerializeField, Tooltip("Movement speed when sprinting")]
        private float _sprintSpeed = 5f;
        [SerializeField, Tooltip("How quickly the character rotates to face movement direction")]
        private float _rotationSpeed = 8f;
        [SerializeField, Tooltip("Audio source for footstep sounds")]
        private AudioSource _footstepSound;
        [SerializeField, Tooltip("Particle system for dust effects during movement")]
        public ParticleSystem _dustParticles;

        // PRIVATE METHODS

        protected override void OnInitialize()
        {
            _dustParticles.Stop();
        }

        protected override void OnFixedUpdate()
        {
            var input = Owner.Input.CurrentInput;
            var desires = Owner.Desires;

            var moveDirection = input.GetMoveDirection();

            // Smoothly rotate character to face movement direction
            if (moveDirection != Vector3.zero)
            {
                var currentRotation = Owner.KCC.TransformRotation;
                var targetRotation = Quaternion.LookRotation(moveDirection);
                desires.Rotation = Quaternion.Lerp(currentRotation, targetRotation, _rotationSpeed * Runner.DeltaTime);
            }

            // Determine movement speed based on sprint state and area restrictions
            float speed = input.Walk || (Owner.Area != null && Owner.Area.AllowSprint == false) ? _walkSpeed : _sprintSpeed;

            desires.MoveVelocity = moveDirection * speed;
            desires.Jump = Owner.KCC.IsGrounded && input.Jump;
            desires.Interact = Owner.Desires.Interactable != null && input.Interact;
        }

        protected override void OnEnterStateRender()
        {
            _dustParticles.Play();
        }

        protected override void OnRender()
        {
            var kcc = Owner.KCC;

            // Adjust footstep sound based on movement state
            _footstepSound.enabled = kcc.IsGrounded && kcc.RealSpeed > 1f;
            _footstepSound.pitch = kcc.RealSpeed > _sprintSpeed - 1 ? 1.5f : 1f;

            // Toggle dust particles based on movement
            var emission = _dustParticles.emission;
            emission.enabled = kcc.IsGrounded && kcc.RealSpeed > 1f;
        }

        protected override void OnExitStateRender()
        {
            _dustParticles.Stop();
        }
    }
}
