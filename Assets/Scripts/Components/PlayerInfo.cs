using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Holds necessary player data that each client should have
    /// even when target player is outside the area of interest.
    /// </summary>
    public sealed class PlayerInfo : ContextBehaviour<SceneContext>
    {
        [Networked]
        public int AreaId { get; private set; } = -1;

        private Player _player;

        public void SetPlayer(Player player)
        {
            _player = player;
        }

        public override void Spawned()
        {
#if UNITY_EDITOR
            name = $"{Object.StateAuthority} Info";
#endif

            Context.GameManager.AllPlayerInfos.TryAdd(Object.Id, this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Context.GameManager.AllPlayerInfos.Remove(Object.Id);
        }

        public override void FixedUpdateNetwork()
        {
            AreaId = _player.AreaId;
        }
    }
}
