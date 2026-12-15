using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FusionCasualMMO
{
    /// <summary>
    /// Manages network connections and session transfers in the game.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public class ConnectionManager : Singleton<ConnectionManager>
    {
        // CONSTANTS

        /// <summary>
        /// Sessions with this name prefix are not visible for matchmaking and can be joined only by entering the exact session name.
        /// </summary>
        public const string PrivateSessionPrefix = "private";

        // PUBLIC MEMBERS

        public bool         IsRunning    => _runnerInstance != null && _runnerInstance.IsRunning;
        public string       StatusText   { get; private set; }
        public TransferData TransferData { get; private set; }

        public event Action StatusUpdated;

        // PRIVATE MEMBERS

        [SerializeField]
        private NetworkRunner _runnerPrefab;
        [SerializeField]
        private UILoading _loadingUI;
        [SerializeField]
        private string _gameScenePath = "Assets/Scenes/Game.unity";

        [SerializeField]
        private bool _logAllStatusChanges;

        private NetworkRunner _runnerInstance;

        // PUBLIC METHODS

        /// <summary>
        /// Starts a new network session and connects to a game.
        /// </summary>
        /// <param name="sessionName">The name of the session to join or create.</param>
        /// <param name="sceneRef">The reference to the scene to load.</param>
        /// <param name="mode">The game mode to use (e.g., SinglePlayer, Shared, Host).</param>
        /// <returns>The result of the start game attempt.</returns>
        public async Awaitable<StartGameResult> Connect(string sessionName, SceneRef sceneRef, GameMode mode)
        {
            // Disconnect and reload to main game scene
            await Disconnect(true);

            // Prepare fresh runner instance
            _runnerInstance = Instantiate(_runnerPrefab);

            // Add listener for shutdowns so we can handle unexpected shutdowns
            var events = _runnerInstance.GetComponent<NetworkEvents>();
            events.OnShutdown.AddListener(OnShutdown);

            // Object inactivity threshold needs to be increased so interpolation stays smooth
            // even when SentPriority is set to a high value (see SendPriorityByDistance component).
            NetworkProjectConfig.Global.Simulation.ObjectInactivityThreshold = 0.61f;

            var sceneInfo = new NetworkSceneInfo();
            sceneInfo.AddSceneRef(sceneRef);

            var startArguments = new StartGameArgs()
            {
                GameMode = mode,
                SessionName = sessionName,
                SessionNameGenerator = GetSessionName,
                // We need to specify a session property for matchmaking to decide where the player wants to join.
                // Otherwise players from main Game scene could connect to existing Dungeon game etc.
                SessionProperties = new Dictionary<string, SessionProperty> { ["Scene"] = sceneRef.AsIndex },
                // Invisible sessions are excluded from random matchmaking, players need to know the session name to join.
                IsVisible = IsPrivateSession(sessionName) == false,
                Scene = sceneInfo,
            };

            SetStatus(startArguments.GameMode == GameMode.Single ? "Starting single-player..." : "Connecting...");

            var startGameResult = await _runnerInstance.StartGame(startArguments);

            if (startGameResult.Ok)
            {
                SetStatus(string.Empty);
            }
            else
            {
                SetStatus($"Connection Failed: {startGameResult.ShutdownReason}");
            }

            return startGameResult;
        }

        /// <summary>
        /// Disconnects from the current session and optionally reloads the game scene.
        /// </summary>
        /// <param name="reloadGameScene">Whether to reload the game scene after disconnecting.</param>
        /// <param name="status">Optional status message to display after disconnecting.</param>
        public async Awaitable Disconnect(bool reloadGameScene, string status = null)
        {
            if (_runnerInstance == null)
                return;

            SetStatus("Disconnecting...");

            // Remove shutdown listener since we are disconnecting deliberately
            var events = _runnerInstance.GetComponent<NetworkEvents>();
            events.OnShutdown.RemoveListener(OnShutdown);

            var runner = _runnerInstance;

            // Invalidate runner instance immediately
            _runnerInstance = null;

            await runner.Shutdown();

            if (status != null)
            {
                SetStatus($"Disconnected: {status}", true);
            }
            else
            {
                SetStatus(string.Empty);
            }

            if (reloadGameScene)
            {
                // When doing full disconnect, clear past transfer data
                TransferData = null;

                // Reset of scene network objects is needed, reload the whole scene
                await SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(_gameScenePath));
            }
        }

        /// <summary>
        /// Transfers the player to a new session using the provided transfer data.
        /// </summary>
        /// <param name="transferData">Data describing the transfer details and player state</param>
        /// <param name="delay">Optional delay before starting the transfer.</param>
        public async Awaitable Transfer(TransferData transferData, float delay = 0f)
        {
            // Transfers reconnect the single runner that ConnectionManager owns. In batch mode the
            // runners are owned by BatchModeManager instead, so there is no managed runner to
            // transfer - bail out rather than dereferencing a null runner further below.
            if (_runnerInstance == null)
            {
                Debug.LogWarning("ConnectionManager.Transfer skipped: no runner is managed by ConnectionManager (expected in batch mode).");
                return;
            }

            TransferData = transferData;

            try
            {
                SetStatus($"Transfer Started - origin session ({TransferData.OriginSessionName}), target session ({TransferData.TargetSessionName})");

                if (delay > 0f)
                {
                    await Awaitable.WaitForSecondsAsync(delay);
                }

                await _loadingUI.ShowLoading();

                // Use same game mode for new session
                var gameMode = _runnerInstance.GameMode;

                await Disconnect(false);

                var connectionResult = await Connect(TransferData.TargetSessionName, TransferData.TargetScene, gameMode);
                if (connectionResult.Ok == false)
                {
                    throw new Exception($"Transfer runner start failed: {connectionResult.ShutdownReason}");
                }

                while (_runnerInstance.IsSceneManagerBusy)
                    await Awaitable.NextFrameAsync();

                await _loadingUI.HideLoading();

                SetStatus(string.Empty);
            }
            catch (Exception e)
            {
                Debug.LogException(e);

                TransferData = null;

                await _loadingUI.HideLoading();
                await Disconnect(true, "Transfer Failed");
            }
        }

        public static string GetSessionName()
        {
            // ToString("N") generates guid without dashes and take only
            // first 16 characters so it can be saved safely in RemotePortal NetworkBehaviour.
            return Guid.NewGuid().ToString("N").Substring(0, 16);
        }

        public static bool IsPrivateSession(string sessionName)
        {
            return sessionName != null && sessionName.StartsWith(PrivateSessionPrefix, StringComparison.OrdinalIgnoreCase);
        }

        // PRIVATE METHODS

        private void OnShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            // Unexpected shutdown happened (e.g. connection lost)

            SetStatus($"Shutdown: {reason}", true);

            // Reset of scene network objects is needed, reload the whole scene
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void SetStatus(string status, bool isWarning = false)
        {
            StatusText = status;
            StatusUpdated?.Invoke();

            if (isWarning)
            {
                Debug.LogWarning($"<color=cyan>Connection Manager: </color>{status}");
            }
            else if (_logAllStatusChanges)
            {
                var statusLog = status.HasValue() == false ? "Done" : status;
                Debug.Log($"<color=cyan>Connection Manager: </color>{statusLog}");
            }
        }
    }
}
