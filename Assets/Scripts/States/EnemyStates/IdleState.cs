namespace FusionCasualMMO
{
    /// <summary>
    /// Represents the idle state of an enemy where it remains stationary and doesn't perform any actions.
    /// This state is typically used when the enemy is not engaged in combat or other activities.
    /// </summary>
    public class IdleState : EnemyStateBehaviour
    {
        protected override void OnEnterState()
        {
            Owner.StopMovement();
        }
    }
}
