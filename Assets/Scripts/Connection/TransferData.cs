using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents the data required to transfer a player from one session to another.
    /// </summary>
    public class TransferData
    {
        public string             OriginSessionName;
        public string             OriginSceneName;
        public PlayerTransferData PlayerData;

        public string             TargetSessionName;
        public SceneRef           TargetScene;
        public string             TargetPortalId;
    }

    /// <summary>
    /// Represents the player's state data to be preserved during a session transfer.
    /// </summary>
    public class PlayerTransferData
    {
        public int     Level;
        public int     XP;
        public int     CurrentHealth;
        public int     Coins;
        public float[] AbilityCooldowns;
    }
}
