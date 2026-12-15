using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles melee attack behavior for enemies, including damage calculation, hit detection, and attack animations.
    /// Uses a box cast for hit detection.
    /// </summary>
    public class MeleeAttackState : EnemyStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Base damage dealt to the target per hit")]
        private int _damage = 10;
        [SerializeField, Tooltip("Additional damage per enemy level")]
        private int _damagePerLevel = 1;
        [SerializeField, Tooltip("Total duration of the attack state")]
        private float _attackDuration = 2f;
        [SerializeField, Tooltip("Delay before the actual hit is registered")]
        private float _hitDelay = 0.5f;
        [SerializeField, Tooltip("Delay before the attack animation starts")]
        private float _animationDelay = 0.2f;
        [SerializeField, Tooltip("Layer mask for hit detection")]
        private LayerMask _hitMask;
        [SerializeField, Tooltip("Size of the attack hitbox")]
        private Vector3 _attackBoxExtents = new (0.5f, 1f, 0.5f);
        [SerializeField, Tooltip("Audio played when enemy starts attacking")]
        private AudioSetup _attackSpeech;
        [SerializeField, Tooltip("Sound effect played during attack")]
        private AudioSetup _attackSound;
        [SerializeField, Tooltip("Sound effect played when attack hits target")]
        private AudioSetup _bodyHitSound;

        [Networked, OnChangedRender(nameof(BodyHitCountChanged))]
        private int _bodyHitCount { get; set; }

        private Collider[] _hitColliders;

        private bool _attackPending;
        private bool _animationPending;

        // StateBehaviour INTERFACE

        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            // Allow interruption by higher priority states before animation starts
            if (nextState.Priority > Priority && Machine.StateTime < _animationDelay)
                return true;

            return Machine.StateTime >= _attackDuration;
        }

        protected override void OnEnterState()
        {
            _attackPending = true;
        }

        protected override void OnFixedUpdate()
        {
            if (_attackPending)
            {
                var target = Runner.FindObject(Owner.Blackboard.Target);
                if (target != null)
                {
                    // Rotate towards target before initiating attack
                    Owner.Blackboard.Rotation = Quaternion.LookRotation(target.transform.position - Owner.KCC.Position).eulerAngles.y;
                }
            }

            if (_attackPending && Machine.StateTime > _hitDelay)
            {
                Attack();
                _attackPending = false;
            }

            if (Machine.StateTime > _attackDuration)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        protected override void OnEnterStateRender()
        {
            _animationPending = true;

            Owner.PlaySpeech(_attackSpeech);
            Owner.PlaySoundEffect(_attackSound);
        }

        protected override void OnRender()
        {
            if (_animationPending && Machine.StateTime > _animationDelay)
            {
                Owner.Animator.SetTrigger(AnimatorId.MeleeAttack);
                _animationPending = false;
            }
        }

        // PRIVATE METHODS

        private void Attack()
        {
            _hitColliders ??= new Collider[4];

            // Position hitbox slightly in front and above the enemy root
            var hitboxCenter = transform.position + transform.forward + Vector3.up;
            int hitCount = Runner.GetPhysicsScene().OverlapBox(hitboxCenter, _attackBoxExtents, _hitColliders, transform.rotation, _hitMask);

            for (int i = 0; i < hitCount; i++)
            {
                var health = _hitColliders[i].GetComponentInParent<Health>();
                if (health != null && health.IsAlive)
                {
                    // Calculate total damage including level scaling
                    health.TakeHit(_damage + Owner.Level * _damagePerLevel, Owner.Object.Id);
                    _bodyHitCount++;
                }
            }
        }

        private void BodyHitCountChanged()
        {
            Owner.PlaySoundEffect(_bodyHitSound);
        }
    }
}
