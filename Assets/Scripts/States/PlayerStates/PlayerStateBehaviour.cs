namespace FusionCasualMMO
{
    /// <summary>
    /// Base class for player state behaviors that provides type-safe access to the Player owner.
    /// </summary>
    public class PlayerStateBehaviour : AgentStateBehaviour
    {
        public new Player Owner => base.Owner as Player;
    }

    /// <summary>
    /// Base class for player states that provides type-safe access to the Player owner.
    /// </summary>
    public class PlayerState : AgentState
    {
        public new Player Owner => base.Owner as Player;
    }
}
