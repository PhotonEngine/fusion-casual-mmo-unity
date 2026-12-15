using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;
using System.Linq;

namespace FusionCasualMMO
{
    /// <summary>
    /// Shows in-game menu, handles player connecting/disconnecting to the network game and cursor locking.
    /// </summary>
    public class UIGameMenu : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [Header("Start Game Setup")]
        [SerializeField, Tooltip("Starts the game immediately without showing the menu")]
        private bool _startImmediately;

        [Header("Debug")]
        [SerializeField, Tooltip("For debug purposes it is possible to force single-player game (starts faster)")]
        private bool _forceSinglePlayer;

        [Header("UI Setup")]
        [SerializeField]
        private CanvasGroup _panelGroup;
        [SerializeField]
        private GameObject _menuButton;
        [SerializeField]
        private TMP_InputField _roomText;
        [SerializeField]
        private TMP_InputField _nicknameText;
        [SerializeField]
        private TextMeshProUGUI _statusText;
        [SerializeField]
        private GameObject _startGroup;
        [SerializeField]
        private GameObject _runningGroup;
        [SerializeField]
        private TextMeshProUGUI _stats;
        [SerializeField]
        private GameObject _soundOnGroup;
        [SerializeField]
        private GameObject _soundOffGroup;

        private ConnectionManager _connectionManager;
        private float _statsUpdateCooldown;

        // PUBLIC METHODS

        public async void StartGame()
        {
            PlayerPrefs.SetString("PlayerName", _nicknameText.text);
            _panelGroup.interactable = false;

            var gameMode = Application.isEditor && _forceSinglePlayer ? GameMode.Single : GameMode.Shared;
            var sceneRef = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);

            var connectionResult = await _connectionManager.Connect(_roomText.text, sceneRef, gameMode);

            if (_panelGroup != null)
            {
                _panelGroup.interactable = true;
            }

            if (connectionResult.Ok)
            {
                // Hide panel UI when successfully connected
                ShowPanel(false);

                // Let Multiplayer Play Mode Virtual Players join the same session
                if (gameMode == GameMode.Shared && GetActiveRunner(out NetworkRunner runner))
                {
                    FusionMppm.MainEditor?.Send(new MppmJoinCommand { SessionName = runner.SessionInfo.Name });
                }
            }
        }

        /// <summary>
        /// Joins a specific session. Used by Multiplayer Play Mode Virtual Players to follow the main Editor.
        /// </summary>
        public void JoinSession(string sessionName)
        {
            if (_connectionManager == null || _connectionManager.IsRunning || _panelGroup.interactable == false)
                return; // Not initialized, already connected or connecting

            _roomText.text = sessionName;
            StartGame();
        }

        public async void DisconnectClicked()
        {
            await _connectionManager.Disconnect(true);
        }

        public void TogglePanelVisibility()
        {
            bool isVisible = _panelGroup.gameObject.activeSelf;

            if (isVisible && _connectionManager.IsRunning == false)
                return; // Panel cannot be hidden if the game is not running

            ShowPanel(!isVisible);
        }
        public void ToggleSounds()
        {
            bool soundEnabled = AudioListener.volume > 0f;
            EnableSound(!soundEnabled);
        }

        // MONOBEHAVIOUR

        private void Start()
        {
            if (ApplicationSettings.IsBatchMode)
                return;

            _connectionManager = ConnectionManager.Instance;
            _connectionManager.StatusUpdated += OnStatusUpdated;

            // Load previously saved sounds setup
            EnableSound(PlayerPrefs.GetInt("SoundEnabled", 1) > 0);

            ShowPanel(_connectionManager.IsRunning == false);

            var nickname = PlayerPrefs.GetString("PlayerName");
            if (string.IsNullOrEmpty(nickname))
            {
                nickname = "Player" + Random.Range(10000, 100000);
            }

            _nicknameText.text = nickname;

            // Try to load previous (shutdown) status
            // (scene is always reloaded after disconnect)
            _statusText.text = _connectionManager.StatusText;

            if (_startImmediately && _connectionManager.StatusText.HasValue() == false)
            {
                Debug.LogWarning("Start");
                StartGame();
            }
        }

        private void Update()
        {
            if (ApplicationSettings.IsBatchMode)
            {
                gameObject.SetActive(false);
                return;
            }

            // Enter/Esc key is used for locking/unlocking cursor in game view.
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                TogglePanelVisibility();
            }

            _statsUpdateCooldown -= Time.deltaTime;

            if (_panelGroup.gameObject.activeSelf)
            {
                bool isRunning = _connectionManager.IsRunning;

                _startGroup.SetActive(isRunning == false);
                _runningGroup.SetActive(isRunning);
                _roomText.interactable = isRunning == false;
                _nicknameText.interactable = isRunning == false;

                if (_statsUpdateCooldown <= 0f)
                {
                    UpdateStats();
                    _statsUpdateCooldown = 0.5f;
                }

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDestroy()
        {
            if (_connectionManager != null)
            {
                _connectionManager.StatusUpdated -= OnStatusUpdated;
            }
        }

        private void ShowPanel(bool show)
        {
            _panelGroup.gameObject.SetActive(show);
            _menuButton.gameObject.SetActive(show == false);
        }

        private void UpdateStats()
        {
            if (GetActiveRunner(out NetworkRunner runner) == false)
            {
                _stats.text = string.Empty;
                return;
            }

            _stats.text = $"Connected Players: {runner.ActivePlayers.Count()}\n "
                          + $"Is Master Client: {runner.IsSharedModeMasterClient.ToString()}\n"
                          + $"RTT: {runner.GetPlayerRtt(runner.LocalPlayer) * 1000f:N0} ms";
        }

        private void OnStatusUpdated()
        {
            _statusText.text = _connectionManager.StatusText;
        }

        private void EnableSound(bool value)
        {
            AudioListener.volume = value ? 1f : 0f;
            _soundOnGroup.SetActive(value);
            _soundOffGroup.SetActive(value == false);

            PlayerPrefs.SetInt("SoundEnabled", value ? 1 : 0);
        }

        private static bool GetActiveRunner(out NetworkRunner runner)
        {
            foreach (NetworkRunner instance in NetworkRunner.Instances)
            {
                if (instance != null && instance.IsRunning == true)
                {
                    runner = instance;
                    return true;
                }
            }

            runner = default;
            return false;
        }
    }
}
