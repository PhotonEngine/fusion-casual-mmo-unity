using UnityEngine;
using Fusion.Addons.FSM;

namespace FusionCasualMMO
{
    /// <summary>
    /// Controls enemy wandering behavior, making them move randomly within defined boundaries
    /// while staying within a maximum distance from their spawn point.
    /// </summary>
    public class WanderState : EnemyStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Minimum distance the enemy will wander from its spawn point")]
        private float _minWanderDistance = 3f;
        [SerializeField, Tooltip("Maximum distance the enemy will wander from its current position")]
        private float _maxWanderDistance = 8f;
        [SerializeField, Tooltip("Maximum allowed distance from spawn point before forcing return")]
        private float _maxDistanceFromSpawnPoint = 25f;
        [SerializeField, Tooltip("Maximum time to stay in wander state before transitioning")]
        private float _maxWanderTime = 8f;

        // StateBehaviour INTERFACE

        protected override void OnEnterState()
        {
            Owner.Blackboard.AtDestination = false;

            // Check if enemy has wandered too far from spawn point
            if (Vector3.Distance(Owner.KCC.Position, Owner.Blackboard.SpawnPosition) > _maxDistanceFromSpawnPoint)
            {
                // Force return to area near spawn point
                Owner.Blackboard.Destination = AIUtility.RandomLineOfSightPosition(Owner.Blackboard.SpawnPosition, _minWanderDistance, _maxWanderDistance);
            }
            else
            {
                // Wander from current position
                Owner.Blackboard.Destination = AIUtility.RandomLineOfSightPosition(Owner.KCC.Position, _minWanderDistance, _maxWanderDistance);
            }

            if (Owner.DebugLog)
            {
                Debug.Log($"NEW wander destination: {(Vector3)Owner.Blackboard.Destination}");
            }
        }

        protected override void OnFixedUpdate()
        {
            // Transition to wait state or deactivate when destination reached or time limit exceeded
            if (Owner.Blackboard.AtDestination || Machine.StateTime > _maxWanderTime)
            {
                if (Machine.TryActivateState<WaitState>() == false)
                {
                    Machine.TryDeactivateState(StateId);
                }
            }
        }
    }
}
