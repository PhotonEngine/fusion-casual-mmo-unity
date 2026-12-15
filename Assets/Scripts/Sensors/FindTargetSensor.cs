using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Sensor responsible for finding and selecting valid targets for enemies.
    /// Implements a two-phase targeting system:
    /// 1. Immediate engagement of nearby targets within sixth sense range
    /// 2. Search for targets within spawn area constraints if no immediate target is found
    /// </summary>
    public class FindTargetSensor : EnemySensor
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Enemy will always engage target that is closer than this distance, regardless of other conditions.")]
        private float _sixthSenseDistance = 6f;
        [SerializeField, Tooltip("Maximum distance from spawn point to search for new targets.")]
        private float _searchDistanceFromSpawnPoint = 15f;
        [SerializeField, Tooltip("Maximum distance from spawn point to pursue current target.")]
        private float _pursueDistanceFromSpawnPoint = 30f;
        [SerializeField, Tooltip("Distance bonus applied to current target to prevent target switching when similar targets are available.")]
        private float _currentTargetDistanceBonus = 3f;

        private List<Player> _players = new(32);

        // Sensor INTERFACE

        protected override void OnProcess(NetworkRunner runner)
        {
            // Skip processing if no players are in the same area
            if (Owner.Area != null && Owner.Area.PlayerCount == 0)
                return;

            runner.GetAllBehaviours(_players);

            // Try to find immediate target within sixth sense range first
            var bestTarget = GetCloseTarget(_players);
            if (bestTarget == null)
            {
                // If no immediate target found, search for targets within spawn area constraints
                bestTarget = SearchForTarget(_players);
            }

            Owner.Blackboard.Target = bestTarget != null ? bestTarget.Object : default;

            _players.Clear();
        }

        // PRIVATE METHODS

        /// <summary>
        /// Finds the closest valid target within sixth sense range.
        /// Prioritizes current target by applying a distance bonus.
        /// </summary>
        private Player GetCloseTarget(List<Player> players)
        {
            float bestSqrDistance = float.MaxValue;
            Player bestTarget = null;

            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];

                if (IsTargetValid(player) == false)
                    continue;

                float sqrDistance = Vector3.SqrMagnitude(player.transform.position - Owner.KCC.Position);

                // Apply distance bonus for current target to prevent target switching
                if (player.Object == Owner.Blackboard.Target)
                {
                    sqrDistance -= _currentTargetDistanceBonus * _currentTargetDistanceBonus;
                }

                if (sqrDistance > _sixthSenseDistance * _sixthSenseDistance)
                    continue;

                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestTarget = player;
                }
            }

            return bestTarget;
        }

        /// <summary>
        /// Searches for valid targets within spawn area constraints.
        /// </summary>
        private Player SearchForTarget(List<Player> players)
        {
            var spawnPosition = (Vector3)Owner.Blackboard.SpawnPosition;
            var currentTarget = Owner.Blackboard.Target;

            float bestSqrDistance = float.MaxValue;
            Player bestTarget = null;

            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];

                if (IsTargetValid(player) == false)
                    continue;

                bool isCurrentTarget = player.Object == currentTarget;

                // Use different distance limits based on whether this is the current target
                float maxSqrDistance = isCurrentTarget ? _pursueDistanceFromSpawnPoint * _pursueDistanceFromSpawnPoint
                    : _searchDistanceFromSpawnPoint * _searchDistanceFromSpawnPoint;
                float sqrDistance = Vector3.SqrMagnitude(player.transform.position - spawnPosition);

                if (sqrDistance > maxSqrDistance || sqrDistance >= bestSqrDistance)
                    continue;

                if (CanSeeTarget(player) == false)
                    continue;

                // Apply distance bonus to current target to prevent target switching
                if (isCurrentTarget)
                {
                    sqrDistance -= _currentTargetDistanceBonus * _currentTargetDistanceBonus;
                }

                bestSqrDistance = sqrDistance;
                bestTarget = player;
            }

            return bestTarget;
        }

        private bool IsTargetValid(Player player)
        {
            // Player's outside AoI should not be considered.
            // Their position could be still on the death spot even though player's health
            // is already restored after player respawn.
            if (player.gameObject.activeSelf == false)
                return false;

            if (player.AreaId != Owner.AreaId && Owner.AreaId >= 0)
                return false; // Player is in different area

            return player.Health.IsAlive;
        }

        private bool CanSeeTarget(Player target)
        {
            // Note: Direction does not need to be normalized since
            // we only care if dot product is larger or smaller than zero
            var dirToTarget = target.KCC.Position - Owner.KCC.Position;

            // Check if target is in front of owner
            if (Vector3.Dot(Owner.KCC.TransformDirection, dirToTarget) < 0f)
                return false;

            // Use NavMesh raycast for efficient line of sight check
            return NavMesh.Raycast(Owner.KCC.Position, target.KCC.Position, out _, NavMesh.AllAreas) == false;
        }
    }
}
