using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles player connections (spawning of Player instances).
    /// </summary>
    [DefaultExecutionOrder(-9000)]
    public sealed class GameManager : NetworkBehaviour
    {
        // PUBLIC MEMBERS

        public Player     LocalPlayer     { get; private set; }
        public PlayerInfo LocalPlayerInfo { get; private set; }

        public readonly Dictionary<NetworkId, PlayerInfo> AllPlayerInfos = new(512);

        // PRIVATE MEMBERS

        [SerializeField]
        private Player _playerPrefab;
        [SerializeField]
        private PlayerInfo _playerInfoPrefab;
        [SerializeField]
        private Vector2 _spawnRadius = new(2f, 10f);

        // PUBLIC METHODS

        public (Vector3 Position, Quaternion Rotation) GetSpawnData()
        {
            var randomPositionOffset = Random.insideUnitCircle.normalized * Random.Range(_spawnRadius.x, _spawnRadius.y);
            var position = transform.position + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);
            var rotation = Quaternion.LookRotation(transform.position - position);

            return (position, rotation);
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            foreach (PlayerInfo playerInfo in Runner.GetAllBehaviours<PlayerInfo>())
            {
                AllPlayerInfos.TryAdd(playerInfo.Object.Id, playerInfo);
            }

            var transferData = ConnectionManager.Instance.TransferData;
            if (transferData == null || transferData.TargetPortalId.HasValue() == false)
            {
                RegularSpawn(transferData);
            }
            else
            {
                // Player is transferring from a different scene/room.
                // Find proper portal and spawn there.
                var allPortals = FindObjectsByType<RemotePortal>(FindObjectsSortMode.None);
                bool playerSpawned = false;

                for (int i = 0; i < allPortals.Length; i++)
                {
                    var portal = allPortals[i];

                    if (portal.TargetSceneName == transferData.OriginSceneName)
                    {
                        // Save origin session to all portals heading back to origin scene
                        // so players can return to the same session
                        portal.SetSessionName(transferData.OriginSessionName);
                    }

                    if (playerSpawned == false && portal.PortalId == transferData.TargetPortalId)
                    {
                        PortalSpawn(transferData, portal);
                        playerSpawned = true;
                    }
                }

                if (playerSpawned == false)
                {
                    Debug.LogError($"Target portal with Id {transferData.TargetPortalId} could not be found.");
                    RegularSpawn(transferData);
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            AllPlayerInfos.Clear();

            // Clear the reference because UI can try to access it even after despawn
            LocalPlayer     = null;
            LocalPlayerInfo = null;
        }

        // DEBUG

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, _spawnRadius.x);
            Gizmos.DrawWireSphere(transform.position, _spawnRadius.y);
        }

        private void RegularSpawn(TransferData transferData = null)
        {
            var spawnData = GetSpawnData();

            LocalPlayer = Runner.Spawn(_playerPrefab, spawnData.Position, spawnData.Rotation, Runner.LocalPlayer);
            Runner.SetPlayerObject(Runner.LocalPlayer, LocalPlayer.Object);

            LocalPlayerInfo = Runner.Spawn(_playerInfoPrefab, inputAuthority: Runner.LocalPlayer);
            LocalPlayerInfo.SetPlayer(LocalPlayer);

            if (transferData != null)
            {
                // Sync player data after transfer from different session
                LocalPlayer.LoadPlayerData(transferData.PlayerData);

                Debug.Log($"Regular spawn after transfer, origin session: {transferData.OriginSessionName}");
            }
        }

        private void PortalSpawn(TransferData transferData, RemotePortal portal)
        {
            LocalPlayer = Runner.Spawn(_playerPrefab, portal.transform.position, portal.transform.rotation, Runner.LocalPlayer);
            LocalPlayer.LoadPlayerData(transferData.PlayerData);
            Runner.SetPlayerObject(Runner.LocalPlayer, LocalPlayer.Object);

            LocalPlayerInfo = Runner.Spawn(_playerInfoPrefab, default, default, Runner.LocalPlayer);
            LocalPlayerInfo.SetPlayer(LocalPlayer);

            portal.Use(LocalPlayer);

            Debug.Log($"Portal spawn after transfer, origin session: {transferData.OriginSessionName}");
        }
    }
}
