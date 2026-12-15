using System;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles kinematic projectiles using a data buffer, updating them based on initial data until impact or expiration.
    /// Basic implementation - see Projectiles Essentials/Advanced samples for more features.
    /// </summary>
    public class ProjectileHandler : NetworkBehaviour
    {
        // CONSTANTS

        private const int CAPACITY = 4;

        // PUBLIC MEMBERS

        public Action<RaycastHit> ProcessHit;

        // PRIVATE MEMBERS

        [SerializeField]
        private Projectile _projectilePrefab;

        [Networked]
        private int _projectileCount { get; set; }
        [Networked, Capacity(CAPACITY)]
        private NetworkArray<ProjectileData> _projectileData { get; }

        private Projectile[] _projectiles = new Projectile[CAPACITY];
        private int _localProjectileCount;

        // PUBLIC METHODS

        public void Fire(Vector3 position, Vector3 velocity)
        {
            _projectileData.Set(_projectileCount % _projectileData.Length, new ProjectileData()
            {
                FireTick = Runner.Tick,
                FirePosition = position,
                FireVelocity = velocity,
                FinishTick = Runner.Tick + Mathf.RoundToInt(_projectilePrefab.Lifetime / Runner.DeltaTime),
            });

            _projectileCount++;
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            _localProjectileCount = _projectileCount;
        }

        public override void FixedUpdateNetwork()
        {
            int tick = Runner.Tick;

            // Process projectile update
            for (int i = 0; i < _projectileData.Length; i++)
            {
                var data = _projectileData[i];

                if (data.IsActive == false)
                    continue;
                if (data.FinishTick <= tick)
                    continue;

                UpdateProjectile(ref data, tick);

                _projectileData.Set(i, data);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ProcessHit = null;
        }

        public override void Render()
        {
            // Instantiate missing projectile objects
            for (int i = _localProjectileCount; i < _projectileCount; i++)
            {
                int index = i % _projectileData.Length;
                var data = _projectileData[index];

                var previousProjectile = _projectiles[index];
                if (previousProjectile != null)
                {
                    // Destroy the previous projectile instance
                    Destroy(previousProjectile.gameObject);
                }

                var projectile = Instantiate(_projectilePrefab, data.FirePosition, Quaternion.LookRotation(data.FireVelocity));
                _projectiles[index] = projectile;
            }

            // For proxies we move projectiles in remote time frame, for state authority we use local time frame
            float floatTick = Object.RenderTime / Runner.DeltaTime;

            // Update projectile visuals
            for (int i = 0; i < _projectiles.Length; i++)
            {
                var projectile = _projectileData[i];
                var projectileObject = _projectiles[i];

                if (projectile.IsActive == false || projectile.FinishTick < floatTick)
                {
                    if (projectileObject != null)
                    {
                        // Destroy finished projectile instance
                        Destroy(projectileObject.gameObject);
                    }

                    continue;
                }

                if (projectileObject == null)
                    continue;

                if (projectile.HitPosition != default)
                {
                    projectileObject.transform.position = projectile.HitPosition;
                    projectileObject.ShowHitEffect();
                }
                else
                {
                    projectileObject.transform.position = GetMovePosition(ref projectile, floatTick);
                }
            }

            _localProjectileCount = _projectileCount;
        }

        // PRIVATE METHODS

        private void UpdateProjectile(ref ProjectileData projectileData, int tick)
        {
            if (projectileData.HitPosition != default)
                return;

            var previousPosition = GetMovePosition(ref projectileData, tick - 1f);
            var nextPosition = GetMovePosition(ref projectileData, tick);

            var direction = nextPosition - previousPosition;

            float distance = direction.magnitude;
            direction /= distance; // Normalize

            float radius = _projectilePrefab.Radius;

            if (Runner.GetPhysicsScene().SphereCast(previousPosition - direction * radius, radius,
                    direction, out RaycastHit hit, distance + radius, _projectilePrefab.HitMask))
            {
                ProcessHit?.Invoke(hit);

                projectileData.HitPosition = hit.point;
                projectileData.FinishTick = tick + Mathf.RoundToInt(_projectilePrefab.LifetimeAfterHit / Runner.DeltaTime);
            }
        }

        private Vector3 GetMovePosition(ref ProjectileData data, float currentTick)
        {
            float time = (currentTick - data.FireTick) * Runner.DeltaTime;

            if (time <= 0f)
                return data.FirePosition;

            var gravity = new Vector3(0f, -_projectilePrefab.Gravity, 0f);
            return data.FirePosition + (Vector3)data.FireVelocity * time + gravity * time * time * 0.5f;
        }

        // DATA STRUCTURES

        private struct ProjectileData : INetworkStruct
        {
            public bool IsActive => FireTick > 0;

            public int FireTick;
            public int FinishTick;

            public Vector3Compressed FirePosition;
            public Vector3Compressed FireVelocity;
            public Vector3Compressed HitPosition;
        }
    }
}
