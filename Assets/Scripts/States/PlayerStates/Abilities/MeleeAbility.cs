using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles the player's melee attack ability, including hit detection, damage calculation, and visual/audio effects.
    /// The ability uses a box cast to detect hits and automatically targets the nearest enemy in front of the player.
    /// </summary>
    public class MeleeAbility : Ability
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Base damage dealt by the melee attack")]
        private int _damage = 10;
        [SerializeField, Tooltip("Additional damage per level")]
        private int _damagePerLevel = 1;
        [SerializeField, Tooltip("Total duration of the attack animation")]
        private float _attackDuration = 2f;
        [SerializeField, Tooltip("Delay before the hit detection occurs")]
        private float _hitDelay = 0.5f;
        [SerializeField, Tooltip("Speed at which the player rotates to face the target")]
        private float _rotateToTargetSpeed = 15f;
        [SerializeField, Tooltip("Layer mask for enemy detection")]
        private LayerMask _enemyMask;
        [SerializeField, Tooltip("Half-size of the attack hitbox")]
        private Vector3 _attackBoxExtents = new (1f, 0.5f, 0.8f);
        [SerializeField, Tooltip("Layer mask for hit detection")]
        private LayerMask _hitMask;
        [SerializeField, Tooltip("Visual effect for the sword swoosh")]
        private ParticleSystem _swordEffect;
        [SerializeField, Tooltip("Time range during which the sword effect is visible")]
        private Vector2 _swordEffectTimeRange;

        [Header("Audio")]
        [SerializeField, Tooltip("Voice line played during attack")]
        private AudioSetup _attackSpeech;
        [SerializeField, Tooltip("Sound effect for the attack swing")]
        private AudioSetup _attackSound;
        [SerializeField, Tooltip("Sound effect for hitting an enemy")]
        private AudioSetup _bodyHitSound;
        [SerializeField, Tooltip("Sound effect for hitting foliage")]
        private AudioSetup _foliageHitSound;

        [Networked, OnChangedRender(nameof(HitTypeChanged))]
        private EHitType _hitType { get; set; }

        private Collider[] _hitColliders;
        private bool _attackPending;
        private Quaternion _attackRotation;

        // Ability INTERFACE

        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            base.CanExitState(nextState);

            return Machine.StateTime >= _attackDuration;
        }

        protected override void OnEnterState()
        {
            base.OnEnterState();

            _attackPending = true;
            _attackRotation = Quaternion.LookRotation(GetAttackDirection());
            _hitType = EHitType.None;
        }

        protected override void OnFixedUpdate()
        {
            base.OnFixedUpdate();

            // Execute attack after the hit delay
            if (_attackPending && Machine.StateTime > _hitDelay)
            {
                Attack();
                _attackPending = false;
            }

            // Smoothly rotate towards the target
            Owner.Desires.Rotation = Quaternion.Lerp(Owner.KCC.TransformRotation, _attackRotation, _rotateToTargetSpeed * Runner.DeltaTime);

            // End the ability after the attack duration
            if (Machine.StateTime > _attackDuration)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        protected override void OnEnterStateRender()
        {
            base.OnEnterStateRender();

            _swordEffect.Play();

            // Play random attack animation
            Owner.Animator.SetInteger(AnimatorId.AttackId, Random.Range(0, 2));
            Owner.Animator.SetTrigger(AnimatorId.MeleeAttack);

            Owner.PlaySpeech(_attackSpeech);
            Owner.PlaySoundEffect(_attackSound);
        }

        protected override void OnRender()
        {
            base.OnRender();

            var emission = _swordEffect.emission;
            emission.enabled = Machine.StateTime > _swordEffectTimeRange.x && Machine.StateTime < _swordEffectTimeRange.y;
        }

        protected override void OnExitStateRender()
        {
            _swordEffect.Stop();

            base.OnExitStateRender();
        }

        // PRIVATE METHODS

        private void Attack()
        {
            _hitColliders ??= new Collider[4];

            // Position the hitbox slightly in front and above the player root
            var hitboxCenter = transform.position + transform.forward + Vector3.up;
            int hitCount = Runner.GetPhysicsScene().OverlapBox(hitboxCenter, _attackBoxExtents, _hitColliders, transform.rotation, _hitMask);

            for (int i = 0; i < hitCount; i++)
            {
                var health = _hitColliders[i].GetComponentInParent<Health>();
                if (health != null)
                {
                    health.TakeHit(_damage + _damagePerLevel * Owner.Level, Owner.Object.Id);
                    _hitType = EHitType.Body;
                }
                else if (_hitType == EHitType.None)
                {
                    _hitType = EHitType.Foliage;
                }
            }
        }

        private Vector3 GetAttackDirection()
        {
            var moveDirection = Owner.Input.CurrentInput.GetMoveDirection();

            // Scan for enemies within range
            int enemyCount = Runner.GetPhysicsScene().OverlapSphere(Owner.KCC.Position, 6f, _hitColliders, _enemyMask, QueryTriggerInteraction.Collide);

            var playerPosition = Owner.KCC.Position;
            var playerForward = Owner.KCC.TransformDirection;

            // Track best target in front and behind the player
            Vector3? bestDirection = null;
            float bestTargetSqrDistance = float.MaxValue;
            Vector3? fallbackDirection = null;
            float fallbackTargetSqrDistance = float.MaxValue;

            // Find the closest enemy in front and behind the player
            for (int i = 0; i < enemyCount; i++)
            {
                var enemyPosition = _hitColliders[i].transform.position;
                var directionToEnemy = enemyPosition - playerPosition;
                directionToEnemy.y = 0f;

                bool isBehindPlayer = Vector3.Dot(playerForward, directionToEnemy) < 0f;
                float sqrDistance = directionToEnemy.sqrMagnitude;

                if (isBehindPlayer)
                {
                    if (sqrDistance > fallbackTargetSqrDistance)
                        continue;

                    fallbackDirection = directionToEnemy;
                    fallbackTargetSqrDistance = sqrDistance;
                }
                else
                {
                    if (sqrDistance > bestTargetSqrDistance)
                        continue;

                    bestDirection = directionToEnemy;
                    bestTargetSqrDistance = sqrDistance;
                }
            }

            if (bestDirection.HasValue)
                return bestDirection.Value;

            // Use movement direction if no front target and player is moving
            if (moveDirection != Vector3.zero)
                return moveDirection;

            // Fall back to behind target or player's forward direction
            return fallbackDirection.HasValue ? fallbackDirection.Value : Owner.KCC.TransformDirection;
        }

        private void HitTypeChanged()
        {
            if (_hitType == EHitType.None)
                return;

            var sound = _hitType == EHitType.Body ? _bodyHitSound : _foliageHitSound;
            Owner.PlaySoundEffect(sound);
        }

        // DATA STRUCTURES

        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public enum EHitType
        {
            None,
            Body,
            Foliage,
        }
    }
}
