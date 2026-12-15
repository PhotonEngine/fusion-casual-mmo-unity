using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Manages authority distribution of enemies among players in a distributed network environment.
    /// This sensor ensures efficient enemy control by dynamically assigning and releasing authority
    /// based on player proximity and current load balancing.
    /// </summary>
    public class AIControlSensor : PlayerSensor
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Distance threshold (in meters) within which free enemies are automatically claimed by the player.")]
        private float _minControlDistance = 30f;
        [SerializeField, Tooltip("Maximum distance (in meters) beyond which controlled enemies are released back to the network.")]
        private float _maxControlDistance = 80f;
        [SerializeField, Tooltip("Optimal number of enemies this player should control for balanced gameplay.")]
        private int _idealControlledEnemies = 20;
        [SerializeField, Tooltip("Hard limit on the maximum number of enemies this player can control simultaneously.")]
        private int _maxControlledEnemies = 64;

        private List<Enemy> _allEnemies;
        private Dictionary<NetworkId, int> _sentRequests;

        // Sensor INTERFACE

        protected override void OnProcess(NetworkRunner runner)
        {
            if (runner.IsSinglePlayer)
                return; // No authority changes in singleplayer

            var playerRef = Owner.Object.StateAuthority;
            var playerPosition = Owner.KCC.Position;

            _sentRequests ??= new Dictionary<NetworkId, int>(64);
            _allEnemies ??= new(64);

            _allEnemies.Clear();
            runner.GetAllBehaviours(_allEnemies);

            Enemy furthestControlledEnemy = null;
            float furthestSqrDistance = float.MinValue;

            Enemy closestFreeEnemy = null;
            float closestSqrDistance = float.MaxValue;

            int controlledEnemies = 0;

            for (int i = 0; i < _allEnemies.Count; i++)
            {
                var enemy = _allEnemies[i];
                var enemyAuthority = enemy.Object.StateAuthority;

                // Skip if we've recently requested/released authority for this enemy
                if (_sentRequests.TryGetValue(enemy.Object.Id, out int requestValidUntil) && requestValidUntil > runner.Tick)
                    continue;

                if (enemyAuthority == playerRef)
                {
                    controlledEnemies++;

                    // Only consider alive enemies for authority release
                    if (enemy.Health.IsAlive == false)
                        continue;

                    float sqrDistance = Vector3.SqrMagnitude(enemy.transform.position - playerPosition);

                    if (sqrDistance > furthestSqrDistance)
                    {
                        furthestSqrDistance = sqrDistance;
                        furthestControlledEnemy = enemy;
                    }
                }
                else if (enemyAuthority == PlayerRef.None || runner.IsPlayerValid(enemyAuthority) == false)
                {
                    float sqrDistance = Vector3.SqrMagnitude(enemy.transform.position - playerPosition);

                    if (sqrDistance < closestSqrDistance)
                    {
                        closestSqrDistance = sqrDistance;
                        closestFreeEnemy = enemy;
                    }
                }
            }

            // Release authority of furthest enemy if conditions are met
            if (CanReleaseEnemy(furthestControlledEnemy, furthestSqrDistance, controlledEnemies))
            {
                Debug.Log($"Player {runner.LocalPlayer} - Trying to RELEASE authority of {furthestControlledEnemy.gameObject.name} (Id {furthestControlledEnemy.Object.Id}, Authority {furthestControlledEnemy.Object.Id})", furthestControlledEnemy.gameObject);
                furthestControlledEnemy.Object.ReleaseStateAuthority();

                // Prevent authority requests for this enemy for 1 second
                _sentRequests[furthestControlledEnemy.Object.Id] = runner.Tick + runner.TickRate;
            }

            // Request authority of closest free enemy if conditions are met
            if (CanRequestEnemy(closestFreeEnemy, closestSqrDistance, controlledEnemies))
            {
                Debug.Log($"Player {runner.LocalPlayer} - Trying to REQUEST authority of {closestFreeEnemy.gameObject.name} (Id {closestFreeEnemy.Object.Id}, Authority {closestFreeEnemy.Object.Id})", closestFreeEnemy.gameObject);
                closestFreeEnemy.Object.RequestStateAuthority();

                // Prevent authority requests for this enemy for 1 second
                _sentRequests[closestFreeEnemy.Object.Id] = runner.Tick + runner.TickRate;
            }
        }

        // PRIVATE METHODS

        private bool CanReleaseEnemy(Enemy enemy, float sqrDistance, int controlledEnemies)
        {
            if (enemy == null)
                return false;

            // Force release if exceeding maximum controlled enemies
            if (controlledEnemies > _maxControlledEnemies)
                return true;

            // Release enemy that is too far
            return sqrDistance > _maxControlDistance * _maxControlDistance;
        }

        private bool CanRequestEnemy(Enemy enemy, float sqrDistance, int controlledEnemies)
        {
            if (enemy == null)
                return false;

            // Always claim very close enemies
            if (sqrDistance < _minControlDistance * _minControlDistance)
                return true;

            // Don't claim more enemies if we're at ideal count
            if (controlledEnemies >= _idealControlledEnemies)
                return false;

            // Claim enemies within the middle range of our control distance
            float middleDistance = (_minControlDistance + _maxControlDistance) * 0.5f;
            return sqrDistance < middleDistance * middleDistance;
        }

        // DEBUG

        private void OnDrawGizmosSelected()
        {
            if (Application.isPlaying == false)
                return;

            // Visualize the maximum control distance in the editor
            Gizmos.DrawWireSphere(transform.position, _maxControlDistance);
        }
    }
}
