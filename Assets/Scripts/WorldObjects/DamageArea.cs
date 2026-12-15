using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents an area of effect damage zone that periodically deals damage to entities within its radius.
    /// The damage area is network-synchronized and can be owned by a player, with damage scaling based on level.
    /// </summary>
    public class DamageArea : NetworkBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Radius of the damage area in meters")]
        private float _radius = 3f;
        [SerializeField, Tooltip("Base damage dealt per hit")]
        private int _damagePerHit = 5;
        [SerializeField, Tooltip("Additional damage per level of the owner")]
        private int _damageIncreasePerLevel = 1;
        [SerializeField, Tooltip("Time between damage ticks in seconds")]
        private float _hitTime = 0.2f;
        [SerializeField, Tooltip("Initial delay before first damage tick")]
        private float _activationTime = 0.2f;
        [SerializeField, Tooltip("Total duration the damage area remains active")]
        private float _activeTime = 3f;
        [SerializeField, Tooltip("Layers that can be damaged by this area")]
        private LayerMask _hitLayerMask;
        [SerializeField, Tooltip("Visual effect played while the area is active")]
        private ParticleSystem _activeEffect;
        [SerializeField, Tooltip("Sound effect played while the area is active")]
        private AudioEffect _activeSound;

        [Networked, OnChangedRender(nameof(IsActiveChanged))]
        private NetworkBool _isActive { get; set; }

        private float _hitCooldown;
        private float _runningTime;
        private Player _owner;

        private static Collider[] _colliders = new Collider[16];

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            base.Spawned();

            if (HasStateAuthority)
            {
                // Wait a bit with first hit
                _hitCooldown = _activationTime;

                var playerObject = Runner.GetPlayerObject(Object.StateAuthority);
                _owner = playerObject != null ? playerObject.GetComponent<Player>() : null;
            }

            _runningTime = 0f;
            _isActive = true;
        }

        public override void FixedUpdateNetwork()
        {
            if (_hitCooldown > 0f)
            {
                _hitCooldown -= Runner.DeltaTime;

                if (_hitCooldown < 0f)
                {
                    PerformHit();
                    _hitCooldown += _hitTime;
                }
            }

            _runningTime += Runner.DeltaTime;

            if (_runningTime >= _activeTime)
            {
                _hitCooldown = 0f;
                _isActive = false;
            }

            // Clean up the object after effects have finished playing
            if (_runningTime > _activeTime + 2f)
            {
                Runner.Despawn(Object);
            }
        }

        // PRIVATE METHODS

        private void PerformHit()
        {
            int hits = Runner.GetPhysicsScene().OverlapSphere(transform.position, _radius, _colliders, _hitLayerMask, QueryTriggerInteraction.UseGlobal);
            if (hits > 0)
            {
                NetworkId instigator = _owner != null ? _owner.Object.Id : Object.Id;

                for (int i = 0; i < hits; i++)
                {
                    var health = _colliders[i].GetComponentInParent<Health>();
                    health.TakeHit(_damagePerHit + _damageIncreasePerLevel * _owner.Level, instigator);
                }
            }
        }

        private void IsActiveChanged()
        {
            if (_isActive)
                return;

            if (_activeEffect != null && _activeEffect.isPlaying)
            {
                _activeEffect.Stop();
            }

            if (_activeSound != null && _activeSound.IsPlaying)
            {
                _activeSound.Stop();
            }
        }
    }
}
