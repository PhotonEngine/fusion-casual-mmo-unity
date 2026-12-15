using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles the enemy's hit recovery state when taking damage. During this state, the enemy is temporarily stunned
    /// and cannot perform any actions. The state automatically transitions out after a fixed duration.
    /// </summary>
    public class HitRecoveryState : AgentStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("How long the enemy remains stunned after taking damage")]
        private float _duration = 0.2f;

        // StateBehaviour INTERFACE

        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            // Hit recovery cannot be interrupted
            return false;
        }

        protected override void OnEnterState()
        {
            if (Owner is Enemy enemy)
            {
                // Immediately stop all movement when entering hit recovery
                enemy.StopMovement(true);
            }
        }

        protected override void OnFixedUpdate()
        {
            if (Machine.StateTime > _duration)
            {
                Machine.ForceDeactivateState(StateId);
            }
        }
    }
}
