using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Keeps the shared mode master client role on a focused client. Master client has state authority over chests, enemy spawners
    /// and portals, and in the background (hidden browser tab, paused app) it updates very slowly or not at all.
    /// An unfocused master client hands the role over to the next player id, so the role eventually settles on a focused client.
    /// Needs to be placed on the NetworkRunner game object.
    /// </summary>
    public sealed class MasterClientHandover : SimulationBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Time (in seconds) an unfocused master client waits before handing the role over, after receiving the role or after the previous handover attempt. Limits how fast the role circulates when no player is focused.")]
        private float _handoverDelay = 1f;

        private bool _isMasterClient;
        private bool _isPaused;
        private float _handoverCooldown;

        // SimulationBehaviour INTERFACE

        public override void Render()
        {
            if (Runner.GameMode != GameMode.Shared)
                return;

            UpdateMasterClientState();

            _handoverCooldown -= Time.unscaledDeltaTime;
            if (_handoverCooldown <= 0f)
            {
                TryHandOverMasterClient();
            }
        }

        // MONOBEHAVIOUR

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus == false)
            {
                OnFocusLost();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            _isPaused = isPaused;

            if (isPaused)
            {
                OnFocusLost();
            }
        }

        // PRIVATE METHODS

        private void OnFocusLost()
        {
            // Unity callbacks are invoked also when the runner is not running
            if (Runner == null || Runner.IsRunning == false || Runner.GameMode != GameMode.Shared)
                return;

            // React right away, the application might not get another update for a while (hidden browser tab, paused mobile app)
            TryHandOverMasterClient();
        }

        private bool IsLocalClientFocused()
        {
            // Batch mode clients run without a window and keep updating
            if (ApplicationSettings.IsBatchMode)
                return true;

            return Application.isFocused && _isPaused == false;
        }

        private void UpdateMasterClientState()
        {
            bool isMasterClient = Runner.IsSharedModeMasterClient;
            if (isMasterClient == _isMasterClient)
                return;

            _isMasterClient = isMasterClient;
            Debug.Log($"Player {Runner.LocalPlayer} - Master client role {(isMasterClient ? "acquired" : "lost")}");

            if (isMasterClient)
            {
                _handoverCooldown = _handoverDelay;
            }
        }

        private void TryHandOverMasterClient()
        {
            if (Runner.IsSharedModeMasterClient == false || IsLocalClientFocused())
                return;

            // The switch takes a round trip, do not request it again right away
            _handoverCooldown = _handoverDelay;

            // Find the player with the next player id, wrapping around to the lowest player id
            int localPlayerId = Runner.LocalPlayer.PlayerId;
            PlayerRef nextPlayer = PlayerRef.None;
            PlayerRef firstPlayer = PlayerRef.None;

            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (player == Runner.LocalPlayer)
                    continue;

                if (firstPlayer.IsRealPlayer == false || player.PlayerId < firstPlayer.PlayerId)
                {
                    firstPlayer = player;
                }

                if (player.PlayerId > localPlayerId && (nextPlayer.IsRealPlayer == false || player.PlayerId < nextPlayer.PlayerId))
                {
                    nextPlayer = player;
                }
            }

            PlayerRef newMasterClient = nextPlayer.IsRealPlayer ? nextPlayer : firstPlayer;
            if (newMasterClient.IsRealPlayer == false)
                return; // No other player to hand over to

            Debug.Log($"Player {Runner.LocalPlayer} - Application is not focused, handing master client role over to {newMasterClient}");
            Runner.SetMasterClient(newMasterClient);
        }
    }
}
