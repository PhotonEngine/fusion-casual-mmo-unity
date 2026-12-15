using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// State that handles enemy movement towards a target while maintaining a specified distance.
    /// Implements dynamic pathfinding update intervals based on proximity to target for performance optimization.
    /// </summary>
    public class GoToTargetState : EnemyStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Minimum distance to maintain from target when approaching")]
        private float _distanceFromTarget = 0.5f;

        private float _lastPositionUpdate;

        // StateBehaviour INTERFACE

        protected override bool CanEnterState()
        {
            return Runner.Exists(Owner.Blackboard.Target);
        }

        protected override void OnEnterState()
        {
            _lastPositionUpdate = float.MinValue;
        }

        protected override void OnFixedUpdate()
        {
            var target = Runner.FindObject(Owner.Blackboard.Target);
            if (target == null)
            {
                // Target lost, wait a little bit before returning
                Machine.ForceActivateState<WaitState>();
                return;
            }

            if (Owner.Blackboard.AtDestination == false)
            {
                // Dynamic update intervals: more frequent updates when close to target
                float sqrDistance = Vector3.SqrMagnitude(target.transform.position - Owner.KCC.Position);
                float updateInterval = sqrDistance < 100f ? 0.5f : 1.5f;

                if (Machine.StateTime - _lastPositionUpdate < updateInterval)
                    return;
            }

            SetTargetDestination(target.transform);
            _lastPositionUpdate = Machine.StateTime;
        }

        // PRIVATE MEMBERS

        private void SetTargetDestination(Transform target)
        {
            var directionToOwner = (Owner.KCC.Position - target.position).normalized;
            Owner.Blackboard.Destination = target.position + directionToOwner * _distanceFromTarget;
        }
    }
}
