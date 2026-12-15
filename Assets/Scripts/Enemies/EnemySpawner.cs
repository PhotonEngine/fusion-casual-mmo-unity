using System.Linq;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles enemy spawning in world areas with dynamic scaling based on player count.
    /// Manages spawn cooldowns, enemy counts, and ensures synchronized spawning and despawning across the network.
    /// </summary>
    public class EnemySpawner : NetworkBehaviour
    {
        // CONSTANTS

        private const int MAX_ENEMIES = 18;

        // PUBLIC MEMBERS

        public Area Area { get; set; }
        public NetworkLinkedList<NetworkId> SpawnedEnemies => _spawnedEnemies;

        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Points where enemies can spawn within their respective spawn radius")]
        private SpawnPoint[] _spawnPoints;
        [SerializeField, Tooltip("Tables used to determine which enemy types to spawn")]
        private RollTable[] _enemySpawnTables;
        [SerializeField, Tooltip("Base number of enemies to maintain by the spawner")]
        private int _baseEnemyCount = 3;
        [SerializeField, Tooltip("Whether to increase enemy count based on number of players in the area")]
        private bool _scaleEnemyCountWithMorePlayers = true;
        [SerializeField, Tooltip("Base level for spawned enemies (UI displays level + 1)")]
        private int _baseEnemyLevel = 0;
        [SerializeField, Tooltip("Minimum time between individual enemy spawns")]
        private float _spawnInterval = 1.5f;
        [SerializeField, Tooltip("Time to wait after first enemy death before allowing new spawns")]
        private float _combatInterval = 30f;

        [Networked]
        private TickTimer _spawnCooldown { get; set; }
        [Networked]
        private TickTimer _combatCooldown { get; set; }
        [Networked, Capacity(MAX_ENEMIES)]
        private NetworkLinkedList<NetworkId> _spawnedEnemies { get; }
        [Networked]
        private int _enemyRollCount { get; set; }

        // PUBLIC METHODS

        /// <summary>
        /// Requests despawn of an enemy.
        /// Returns true if the enemy is safe to despawn.
        /// </summary>
        public bool RequestDespawn(NetworkId id)
        {
            RPC_RequestDespawn(id);
            return _spawnedEnemies.Contains(id) == false;
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            if (HasStateAuthority == false)
                return;

            // Random initial delay to prevent synchronized spawning across multiple spawners
            _spawnCooldown = TickTimer.CreateFromSeconds(Runner, Random.Range(0f, 1f));
        }

        public override void FixedUpdateNetwork()
        {
            if (_spawnCooldown.Expired(Runner) == false || _combatCooldown.ExpiredOrNotRunning(Runner) == false)
                return;

            if (ExpectedEnemyCount() > _spawnedEnemies.Count)
            {
                TrySpawnEnemy(_baseEnemyLevel);
                _enemyRollCount++;
            }

            _spawnCooldown = TickTimer.CreateFromSeconds(Runner, _spawnInterval);
            _combatCooldown = default;
        }

        // PRIVATE METHODS

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestDespawn(NetworkId enemyId)
        {
            _spawnedEnemies.Remove(enemyId);

            if (_combatCooldown.IsRunning == false)
            {
                // Start combat cooldown after first enemy death to prevent immediate respawns
                _combatCooldown = TickTimer.CreateFromSeconds(Runner, _combatInterval);
            }
        }

        private void TrySpawnEnemy(int baseLevel)
        {
            // Cycle through spawn tables using enemy count
            var enemyPrefab = _enemySpawnTables[_enemyRollCount % _enemySpawnTables.Length].Roll();

            // Get spawn position within random radius of spawn point
            var spawnPoint = _spawnPoints[_enemyRollCount % _spawnPoints.Length];
            var randomPositionOffset = Random.insideUnitCircle * spawnPoint.SpawnRadius;
            var spawnPosition = spawnPoint.transform.position + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);

            if (enemyPrefab == null)
                return; // Empty roll

            var enemyObject = Runner.Spawn(enemyPrefab, spawnPosition, spawnPoint.transform.rotation, onBeforeSpawned: (_, enemyObject) =>
            {
                var enemy = enemyObject.GetComponent<Enemy>();
                enemy.SpawnerId = Object.Id;
                enemy.BaseLevel = baseLevel;
                enemy.AreaLevel = Area != null ? Area.Level : 0;
            });

            _spawnedEnemies.Add(enemyObject.Id);
        }

        /// <summary>
        /// Calculates expected enemy count based on player count and scaling rules.
        /// </summary>
        private int ExpectedEnemyCount()
        {
            if (_scaleEnemyCountWithMorePlayers == false)
                return _baseEnemyCount;

            int playerCount = Area != null ? Area.PlayerCount : Runner.ActivePlayers.Count();

            float expectedEnemyCount = _baseEnemyCount;
            expectedEnemyCount += playerCount * 0.1f; // 0.1 enemies per each player
            expectedEnemyCount += Mathf.Min(playerCount, 20) * 0.1f; // +0.1 enemies for first 20 players
            expectedEnemyCount += Mathf.Min(playerCount, 8) * 0.2f; // +0.2 enemies for first 8 players
            expectedEnemyCount += Mathf.Min(playerCount, 4) * 0.2f; // +0.2 enemies for first 4 players

            return Mathf.Min(Mathf.FloorToInt(expectedEnemyCount), MAX_ENEMIES);
        }
    }
}
