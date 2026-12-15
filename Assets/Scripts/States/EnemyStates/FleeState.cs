using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Controls enemy behavior when fleeing from a target. The enemy will move away from the target
    /// while gradually decreasing their fear level over time.
    /// </summary>
    public class FleeState : EnemyStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Rate at which fear decreases per second")]
        private float _fearDecreaseRate = 0.2f;

        [SerializeField, Tooltip("Minimum distance to maintain from target while fleeing")]
        private float _minFleeDistance = 4f;

        // StateBehaviour INTERFACE

        protected override void OnFixedUpdate()
        {
            ref var blackboard = ref Owner.Blackboard;

            // Decrease fear over time, ensuring it never goes below 0
            blackboard.Fear = Mathf.Max(0f, blackboard.Fear - _fearDecreaseRate * Runner.DeltaTime);

            // Update flee destination if we've reached the current one
            if (blackboard.AtDestination)
            {
                blackboard.Destination = GetFleeDestination();
            }
        }

        // PRIVATE METHODS

        private Vector3 GetFleeDestination()
        {
            ref var blackboard = ref Owner.Blackboard;
            var target = Runner.FindObject(blackboard.Target);

            if (target == null)
                return blackboard.Destination;

            // Calculate direction vector pointing away from target
            var directionFromTarget = (Owner.KCC.Position - target.transform.position).normalized;
            // Set destination at minimum flee distance in the opposite direction
            return Owner.KCC.Position + directionFromTarget * _minFleeDistance;
        }
    }
}
