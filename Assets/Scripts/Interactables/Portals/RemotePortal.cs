using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles player teleportation between different scenes and sessions in the Fusion Casual MMO.
    /// </summary>
    public class RemotePortal : Portal
    {
        // PUBLIC MEMBERS

        public string PortalId => _portalId;
        public string TargetSceneName => _targetSceneName;

        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Unique identifier for this portal instance")]
        private string _portalId;
        [SerializeField, Tooltip("The name of the scene to teleport to")]
        private string _targetSceneName;
        [SerializeField, Tooltip("Id of the destination portal in the target scene")]
        private string _targetPortalId;

        [Networked]
        private NetworkString<_16> _recentSessionName { get; set; }

        private Awaitable _transferAwaitable;

        // PUBLIC METHODS

        /// <summary>
        /// Sets the session name for this portal. Ensures all players use the same session when teleporting.
        /// </summary>
        /// <param name="newSessionName">The session name to set</param>
        public void SetSessionName(string newSessionName)
        {
            if (_recentSessionName.Length == 0)
            {
                _recentSessionName = newSessionName;
                RPC_SetSessionName(_recentSessionName);
            }
            else if (_recentSessionName != newSessionName)
            {
                Debug.LogError($"Portal session name mismatch - saved ({_recentSessionName}, coming from last player {newSessionName}).");
            }
        }

        // Portal INTERFACE

        protected override bool CanInteract()
        {
            // Only allow interaction if target scene is set and no transfer is in progress
            return string.IsNullOrEmpty(_targetSceneName) == false && (_transferAwaitable == null || _transferAwaitable.IsCompleted);
        }

        protected override void Interact(Player player)
        {
            if (_recentSessionName.Length == 0)
            {
                // This portal wasn't used yet. Come up with a new session
                // name so everyone will use the same session.
                SetSessionName(ConnectionManager.GetSessionName());
            }

            // Validate the target scene
            var scenePath = $"Assets/Scenes/{_targetSceneName}.unity";
            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (sceneIndex < 0)
            {
                Debug.LogError("Scene with path {scenePath} not found");
                return;
            }

            var portalState = player.StateMachine.GetState<PortalState>();

            // Prepare transfer data for transition to a different session
            var transferData = new TransferData
            {
                OriginSessionName = Runner.SessionInfo.Name,
                PlayerData        = player.GetPlayerData(),
                OriginSceneName   = Runner.SceneManager.MainRunnerScene.name,

                TargetSessionName = _recentSessionName.ToString(),
                TargetScene       = SceneRef.FromIndex(sceneIndex),
                TargetPortalId    = _targetPortalId,
            };

            // Start transfer with slight delay to allow for portal effects
            _transferAwaitable = ConnectionManager.Instance.Transfer(transferData, portalState.TransferDelay - 0.2f);

            portalState.EnterPortal = this;
            player.StateMachine.ForceActivateState(portalState.StateId);
        }

        // PRIVATE METHODS

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetSessionName(NetworkString<_16> sessionName)
        {
            _recentSessionName = sessionName;
        }
    }
}
