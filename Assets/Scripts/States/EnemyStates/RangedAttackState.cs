using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles ranged attack behavior for enemies, including projectile firing, effects, and damage calculation.
    /// </summary>
    public class RangedAttackState : EnemyStateBehaviour
    {
        // PRIVATE MEMBERS

        [Header("General")]
        [SerializeField, Tooltip("Component responsible for spawning and managing projectiles")]
        private ProjectileHandler _projectileHandler;
        [SerializeField, Tooltip("Base damage dealt by the ranged attack")]
        private int _damage = 10;
        [SerializeField, Tooltip("Additional damage per enemy level")]
        private int _damagePerLevel = 1;
        [SerializeField, Tooltip("Speed at which projectiles travel")]
        private float _projectileSpeed = 10f;
        [SerializeField, Tooltip("Total duration of the attack state")]
        private float _attackDuration = 2f;
        [SerializeField, Tooltip("Delay before projectile is fired after attack starts")]
        private float _fireDelay = 0.8f;
        [SerializeField, Tooltip("Transform marking the position and direction from which projectiles are fired")]
        private Transform _fireTransform;

        [Header("Effects")]
        [SerializeField, Tooltip("Delay before attack animation starts playing")]
        private float _animationDelay = 0.2f;
        [SerializeField, Tooltip("Particle effect played at the start of the attack")]
        private ParticleSystem _startEffect;
        [SerializeField, Tooltip("Light effect played at the start of the attack")]
        private LightEffect _startLightEffect;
        [SerializeField, Tooltip("Audio played when the enemy speaks during attack")]
        private AudioSetup _attackSpeech;
        [SerializeField, Tooltip("Sound effect played during the attack")]
        private AudioSetup _attackSound;

        [Networked]
        private NetworkBool _pendingFire { get; set; }

        private bool _animationPending;

        // StateBehaviour INTERFACE

        public override void Spawned()
        {
            base.Spawned();

            _projectileHandler.ProcessHit = ProcessHit;
        }

        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            // Allow interruption by higher priority states before animation starts
            if (nextState.Priority > Priority && Machine.StateTime < _animationDelay)
                return true;

            return Machine.StateTime >= _attackDuration;
        }

        protected override void OnEnterState()
        {
            _pendingFire = true;

            Owner.StopMovement();
        }

        protected override void OnFixedUpdate()
        {
            if (_pendingFire)
            {
                var target = Runner.FindObject(Owner.Blackboard.Target);
                if (target != null)
                {
                    // Rotate towards target before firing
                    Owner.Blackboard.Rotation = Quaternion.LookRotation(target.transform.position - Owner.KCC.Position).eulerAngles.y;
                }

                if (Machine.StateTime > _fireDelay)
                {
                    _projectileHandler.Fire(_fireTransform.position, _fireTransform.forward * _projectileSpeed);
                    _pendingFire = false;
                }
            }

            if (Machine.StateTime > _attackDuration)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        protected override void OnEnterStateRender()
        {
            _animationPending = true;

            // Play visual and audio effects
            Owner.PlaySpeech(_attackSpeech);
            Owner.PlaySoundEffect(_attackSound);

            _startEffect.Play();
            _startLightEffect.Play();
        }

        protected override void OnRender()
        {
            if (_animationPending && Machine.StateTime > _animationDelay)
            {
                Owner.Animator.SetTrigger(AnimatorId.RangedAttack);
                _animationPending = false;
            }

            // Stop start effect once projectile is fired
            if (_pendingFire == false && _startEffect.isPlaying)
            {
                _startEffect.Stop();
            }
        }

        protected override void OnExitStateRender()
        {
            // Clean up effects if state is interrupted
            _startEffect.Stop();
        }

        // PRIVATE METHODS

        private void ProcessHit(RaycastHit hit)
        {
            var health = hit.collider.GetComponentInParent<Health>();
            if (health != null && health.IsAlive)
            {
                // Calculate total damage including level scaling
                health.TakeHit(_damage + Owner.Level * _damagePerLevel, Owner.Object.Id);
            }
        }
    }
}
