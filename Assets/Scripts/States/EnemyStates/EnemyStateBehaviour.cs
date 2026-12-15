namespace FusionCasualMMO
{
    /// <summary>
    /// Base class for enemy state behaviors that provides type-safe access to the Enemy owner.
    /// </summary>
    public class EnemyStateBehaviour : AgentStateBehaviour
    {
        public new Enemy Owner => base.Owner as Enemy;
    }

    /// <summary>
    /// Base class for enemy states that provides type-safe access to the Enemy owner.
    /// </summary>
    public class EnemyState : AgentState
    {
        public new Enemy Owner => base.Owner as Enemy;
    }
}
