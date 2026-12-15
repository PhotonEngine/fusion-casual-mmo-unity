using Unity.Cinemachine;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Implements a dash ability that allows the player to quickly move in the input direction.
    /// </summary>
    public class DashAbility : Ability
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Total distance the player will dash in meters.")]
        private float _distance = 5f;
        [SerializeField, Tooltip("How long the dash movement takes in seconds.")]
        private float _duration = 0.3f;
        [SerializeField, Tooltip("Camera that provides visual feedback during the dash.")]
        private CinemachineCamera _dashCamera;
        [SerializeField, Tooltip("Particle effect played during the dash movement.")]
        private ParticleSystem _dashEffect;
        [SerializeField, Tooltip("Sound effect played when the dash begins.")]
        private AudioSetup _dashSound;

        // Ability INTERFACE

        protected override void OnFixedUpdate()
        {
            base.OnFixedUpdate();

            // End dash when duration is exceeded
            if (Machine.StateTime > _duration)
            {
                Machine.TryDeactivateState(StateId);
                return;
            }

            float speed = _distance / _duration;
            var direction = Owner.Input.CurrentInput.GetMoveDirection();

            // Use player's forward direction if no input direction is provided
            if (direction == Vector3.zero)
            {
                direction = Owner.KCC.TransformDirection;
            }

            // Apply movement and rotation
            Owner.Desires.MoveVelocity = direction * speed;
            Owner.Desires.Rotation = Quaternion.LookRotation(direction);
        }

        protected override void OnEnterStateRender()
        {
            base.OnEnterStateRender();

            Owner.Animator.SetTrigger(AnimatorId.Dash);

            if (Owner.HasStateAuthority)
            {
                _dashCamera.enabled = true;
            }

            _dashEffect.Play();
            Owner.PlaySoundEffect(_dashSound);
        }

        protected override void OnExitStateRender()
        {
            _dashCamera.enabled = false;
            _dashEffect.Stop();
        }
    }
}
