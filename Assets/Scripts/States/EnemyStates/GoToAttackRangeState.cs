using Fusion.Addons.FSM;
using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// State that handles enemy movement to maintain optimal attack range from target.
    /// Uses NavMesh raycasting to find positions that maintain line of sight while staying within min/max distance.
    /// </summary>
    public class GoToAttackRangeState : EnemyStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Minimum distance to maintain from target to avoid being too close")]
        private float _minDistance = 3f;
        [SerializeField, Tooltip("Maximum distance to maintain from target to stay within attack range")]
        private float _maxDistance = 12f;
        [SerializeField, Tooltip("Angles to check for line of sight (in degrees) relative to target direction")]
        private float[] _anglesFromTarget = { 0f, -30f, 30f, 60f, -60f, 90f, -90f };
        [SerializeField, Tooltip("Time between position updates to avoid excessive recalculations")]
        private float _positionUpdateInterval = 2f;

        private float _updateCooldown;

        // StateBehaviour INTERFACE

        protected override bool CanEnterState()
        {
            return Runner.Exists(Owner.Blackboard.Target);
        }

        protected override void OnEnterState()
        {
            _updateCooldown = 0f;
        }

        protected override void OnFixedUpdate()
        {
            _updateCooldown -= Runner.DeltaTime;

            if (_updateCooldown > 0f)
                return;

            var target = Runner.FindObject(Owner.Blackboard.Target);
            if (target == null)
            {
                // Target lost, wait a little bit before returning
                Machine.ForceActivateState<WaitState>();
                return;
            }

            Owner.Blackboard.Destination = GetRangedPosition(target.transform.position);
            _updateCooldown = _positionUpdateInterval;
        }

        // PRIVATE MEMBERS

        /// <summary>
        /// Finds the optimal position to maintain attack range while keeping line of sight.
        /// Uses NavMesh raycasting to check multiple angles around the target.
        /// </summary>
        private Vector3 GetRangedPosition(Vector3 targetPosition)
        {
            var currentPosition = Owner.KCC.Position;
            var dirFromTarget = (currentPosition - targetPosition).normalized;

            Vector3 bestPosition = targetPosition;
            float bestSqrDistance = float.MaxValue;

            // Check multiple angles around the target to find positions with line of sight
            for (int i = 0; i < _anglesFromTarget.Length; i++)
            {
                var checkDirection = Quaternion.Euler(0f, _anglesFromTarget[i], 0f) * dirFromTarget;
                var checkPosition = targetPosition + checkDirection * _maxDistance;

                // Use NavMesh raycasting to find valid positions and handle obstacles
                if (NavMesh.Raycast(targetPosition, checkPosition, out var hit, NavMesh.AllAreas))
                {
                    if (Vector3.SqrMagnitude(hit.position - targetPosition) < _minDistance * _minDistance)
                        continue; // Skip positions too close to target

                    // Move slightly away from NavMesh edge to prevent getting stuck
                    checkPosition = hit.position - checkDirection * 0.5f;
                }

                // Skip positions that would result in minimal movement
                float sqrDistance = Vector3.SqrMagnitude(checkPosition - currentPosition);
                if (sqrDistance < 1f)
                    continue;

                if (sqrDistance < bestSqrDistance)
                {
                    bestPosition = checkPosition;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestPosition;
        }
    }
}
