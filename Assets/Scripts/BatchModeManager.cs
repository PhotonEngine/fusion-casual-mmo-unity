using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.PlayerLoop;
using Fusion;
using System;
using UnityEngine.LowLevel;

namespace FusionCasualMMO
{
    /// <summary>
    /// Manages batch mode testing for Fusion Casual MMO, allowing multiple client instances to run simultaneously.
    /// Handles client initialization, scene management, and performance optimizations for batch testing.
    /// </summary>
    public sealed class BatchModeManager : MonoBehaviour
    {
        [Header("Setup")]
        [Tooltip("Enables batch mode simulation, overriding ApplicationSettings")]
        public bool SimulateBatchMode;
        [Tooltip("Enables AI control for player characters in batch mode")]
        public bool RunPlayerAI;
        [Tooltip("Number of client instances to spawn in batch mode")]
        public int BatchModeClients;
        [Tooltip("Custom session name for batch mode testing")]
        public string BatchModeSessionName;
        [Tooltip("Maximum number of clients allowed in the session")]
        public int MaxClients = 20;
        [Tooltip("Prefix used for generating unique player names")]
        public string PlayerNamePrefix;

        [Header("References")]
        [Tooltip("Prefab containing the NetworkRunner component")]
        public NetworkRunner RunnerPrefab;
        [Tooltip("EventSystem reference for UI handling")]
        public EventSystem EventSystem;
        [Tooltip("AudioListener reference for sound management")]
        public AudioListener AudioListener;
        [Tooltip("GameObjects to disable during batch mode")]
        public GameObject[] DisableObjects;

        private bool _isBusy;
        private string  _sessionName;
        private NetworkRunner[] _runners;
        private SceneRef _sceneRef;

        private static BatchModeManager _instance;

        private void Awake()
        {
            // Configure application settings for batch mode if enabled
            if (SimulateBatchMode == true)
            {
                ApplicationSettings.IsBatchMode = true;
                ApplicationSettings.RunPlayerAI = RunPlayerAI;

                if (PlayerNamePrefix.HasValue())
                {
                    ApplicationSettings.HasPlayerNamePrefix = true;
                    ApplicationSettings.PlayerNamePrefix = PlayerNamePrefix;
                }
            }
        }

        private async void Start()
        {
            //DumpPlayerLoopSystems();

            if (ApplicationSettings.IsBatchMode == false)
                return;

            // Configure application performance settings
            Application.targetFrameRate = ApplicationSettings.HasFrameRate ? ApplicationSettings.FrameRate : 60;
            QualitySettings.vSyncCount = 0;

            // Remove unnecessary player loop systems for better performance
            RemovePlayerLoopSystems(typeof(Initialization.DirectorSampleTime));
            RemovePlayerLoopSystems(typeof(EarlyUpdate.UpdateCanvasRectTransform));
            RemovePlayerLoopSystems(typeof(FixedUpdate.AudioFixedUpdate));
            RemovePlayerLoopSystems(typeof(PreLateUpdate.ParticleSystemBeginUpdateAll));
            RemovePlayerLoopSystems(typeof(PreLateUpdate.DirectorUpdateAnimationBegin));
            RemovePlayerLoopSystems(typeof(PreLateUpdate.DirectorUpdateAnimationEnd));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.UpdateAudio));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.PlayerUpdateCanvases));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.ParticleSystemEndUpdateAll));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.UpdateAllRenderers));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.UpdateCustomRenderTextures));
            RemovePlayerLoopSystems(typeof(PostLateUpdate.PlayerEmitCanvasGeometry));

            // Disable audio for better experience
            AudioListener.pause = true;
            AudioListener.volume = 0.0f;

            // Disable specified game objects
            for (int i = 0; i < DisableObjects.Length; ++i)
            {
                DisableObjects[i].SetActive(false);
            }

            // Ensure only one instance is active
            if (_instance != null)
            {
                EventSystem.enabled = false;
                AudioListener.enabled = false;
                return;
            }

            _instance = this;

            if (string.IsNullOrEmpty(BatchModeSessionName) == false && ApplicationSettings.HasSessionName == false)
            {
                ApplicationSettings.HasSessionName = true;
                ApplicationSettings.SessionName = BatchModeSessionName;
            }

            if (BatchModeClients > 0 && ApplicationSettings.HasClients == false)
            {
                ApplicationSettings.HasClients = true;
                ApplicationSettings.Clients = BatchModeClients;
            }

            // Configure network settings for multiple peers
            NetworkProjectConfig.Global.PeerMode = NetworkProjectConfig.PeerModes.Multiple;
            NetworkProjectConfig.Global.Simulation.PlayerCount = MaxClients;

            // Initialize network runners for each client
            int clients = Mathf.Max(ApplicationSettings.Clients, 1);
            _runners = new NetworkRunner[clients];

            _sceneRef = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);

            for (int i = 0; i < clients; ++i)
            {
                await StartClient(i, true);
            }

            _isBusy = false;
        }

        private void Update()
        {
            if (_isBusy == true)
                return;
            if (_runners == null)
                return;

            // Restart any disconnected clients
            for (int i = 0; i < _runners.Length; ++i)
            {
                if (_runners[i] == null)
                {
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                    StartClient(i, false);
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                }
            }
        }

        private async Task StartClient(int index, bool keepBusy)
        {
            _isBusy = true;

            Debug.LogWarning($"Starting Runner[{index}]");

            NetworkRunner runnerInstance = Instantiate(RunnerPrefab);
            _runners[index] = runnerInstance;

            var events = runnerInstance.GetComponent<NetworkEvents>();
            events.OnShutdown.AddListener((runner, reason) => OnShutdown(runner, reason, index));

            var sceneInfo = new NetworkSceneInfo();
            sceneInfo.AddSceneRef(_sceneRef);

            // Configure start arguments for the network runner
            var startArguments = new StartGameArgs()
            {
                GameMode = GameMode.Shared,
                SessionNameGenerator = ConnectionManager.GetSessionName,
                SessionName = ApplicationSettings.SessionName,
                Scene = sceneInfo,
                // Session property for matchmaking to ensure correct scene matching
                SessionProperties = new Dictionary<string, SessionProperty> { ["Scene"] = _sceneRef.AsIndex },
                // Batch mode sessions are always private so regular players do not join them via random matchmaking
                IsVisible = false,
            };

            var startTask = runnerInstance.StartGame(startArguments);
            await startTask;
            await Task.Delay(500);

            _isBusy = keepBusy;
        }

        /// <summary>
        /// Handles cleanup when a client instance shuts down
        /// </summary>
        private void OnShutdown(NetworkRunner runner, ShutdownReason reason, int index)
        {
            Debug.LogWarning($"Runner[{index}] shutdown: {reason}");
            _runners[index] = default;
        }

        /// <summary>
        /// Removes specified player loop systems from the Unity player loop to optimize performance.
        /// </summary>
        /// <param name="playerLoopSystemType">The type of player loop system to remove.</param>
        /// <returns>True if any systems were removed, false otherwise.</returns>
        private static bool RemovePlayerLoopSystems(Type playerLoopSystemType)
        {
            if (playerLoopSystemType == null)
                return false;

            bool setPlayerLoop = false;

            PlayerLoopSystem loopSystem = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0, subSystemCount = loopSystem.subSystemList.Length; i < subSystemCount; ++i)
            {
                PlayerLoopSystem subSystem = loopSystem.subSystemList[i];
                if (subSystem.subSystemList == null)
                    continue;

                bool removedFromSubSystem = false;

                List<PlayerLoopSystem> subSubSystems = new List<PlayerLoopSystem>(subSystem.subSystemList);
                for (int j = subSubSystems.Count - 1; j >= 0; --j)
                {
                    if (subSubSystems[j].type == playerLoopSystemType)
                    {
                        subSubSystems.RemoveAt(j);
                        removedFromSubSystem = true;
                        Debug.LogWarningFormat("Removed Loop System: {0} from: {1}", playerLoopSystemType.FullName, subSystem.type.FullName);
                    }
                }

                if (removedFromSubSystem == true)
                {
                    setPlayerLoop = true;

                    subSystem.subSystemList = subSubSystems.ToArray();
                    loopSystem.subSystemList[i] = subSystem;
                }
            }

            if (setPlayerLoop == true)
            {
                PlayerLoop.SetPlayerLoop(loopSystem);
            }

            return setPlayerLoop;
        }

        /// <summary>
        /// Logs the current player loop system hierarchy to the console for debugging purposes.
        /// This method is used to inspect the structure of Unity's player loop systems.
        /// </summary>
        private static void DumpPlayerLoopSystems()
        {
            Debug.LogWarning("====================================================================================================");

            PlayerLoopSystem loopSystem = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0, subSystemCount = loopSystem.subSystemList.Length; i < subSystemCount; ++i)
            {
                PlayerLoopSystem subSystem = loopSystem.subSystemList[i];

                Debug.LogWarning(subSystem.type.FullName);

                List<PlayerLoopSystem> subSubSystems = new List<PlayerLoopSystem>(subSystem.subSystemList);
                for (int j = 0; j < subSubSystems.Count; ++j)
                {
                    Debug.Log("    " + subSubSystems[j].type.FullName);
                }
            }

            Debug.LogWarning("====================================================================================================");
        }
    }
}
