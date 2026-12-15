using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Manages the main gameplay UI, including health, experience, abilities, and area notifications.
    /// Supports both desktop and mobile platforms with conditional UI elements.
    /// </summary>
    public class UIGameplay : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [Header("References")]
        [SerializeField]
        private GameManager _gameManager;
        [SerializeField]
        private CanvasGroup _canvasGroup;
        [SerializeField]
        private GameObject _aliveGroup;
        [SerializeField]
        private GameObject _deathGroup;
        [SerializeField]
        private TextMeshProUGUI _playerName;
        [SerializeField]
        private TextMeshProUGUI _levelText;
        [SerializeField]
        private Image _healthProgress;
        [SerializeField]
        private CanvasGroup _hitIndicator;
        [SerializeField]
        private UIAbility[] _abilities;
        [SerializeField]
        private Image _experienceProgress;
        [SerializeField]
        private ProgressData _progressData;
        [SerializeField]
        private TextMeshProUGUI _areaText;
        [SerializeField]
        private GameObject _areaNotification;
        [SerializeField]
        private TextMeshProUGUI _areaNotificationText;
        [SerializeField]
        private GameObject _levelUpNotification;
        [SerializeField]
        private TextMeshProUGUI _levelUpNotificationText;
        [SerializeField]
        private UIInteraction _interaction;
        [SerializeField]
        private TextMeshProUGUI _coinsText;

        [Header("Health")]
        [SerializeField]
        private Gradient _healthGradient;

        [Header("UI Sound Setup")]
        [SerializeField]
        private AudioEffect _audioEffect;
        [SerializeField]
        private AudioSetup _hitReceivedSound;
        [SerializeField]
        private AudioSetup _deathSound;
        [SerializeField]
        private AudioSetup _notificationSound;

        private Player _player;
        private int _lastHealth = -1;
        private int _lastXP = -1;
        private int _lastLevel = -1;
        private int _lastCoins = -1;
        private Area _lastArea;

        // PUBLIC METHODS

        public void TriggerAbility(int ability)
        {
            if (_player != null && _player.Input != null)
            {
                _player.Input.TriggerAbility(ability);
            }
        }

        public void TriggerInteraction()
        {
            if (_player != null && _player.Input != null)
            {
                _player.Input.TriggerInteraction();
            }
        }

        // MONOBEHAVIOUR

        private void OnEnable()
        {
            _canvasGroup.alpha = 0f;
            _areaText.text = string.Empty;

            _areaNotification.SetActive(false);
            _levelUpNotification.SetActive(false);

            if (Application.isMobilePlatform && Application.isEditor == false)
            {
                for (int i = 0; i < _abilities.Length; i++)
                {
                    _abilities[i].gameObject.SetActive(true);
                }
            }
        }

        private void Update()
        {
            if (ApplicationSettings.IsBatchMode)
            {
                gameObject.SetActive(false);
                return;
            }

            // Fadeout hit indicator
            _hitIndicator.alpha = Mathf.Lerp(_hitIndicator.alpha, 0f, Time.deltaTime * 2f);

            Player localPlayer = _gameManager.LocalPlayer;
            if (localPlayer == null)
            {
                _canvasGroup.alpha = 0f;
                _player = null;
                return;
            }

            if (localPlayer.HasPlayerData == false)
                return;

            bool isFirstSetup = localPlayer != _player;
            _player = localPlayer;

            if (isFirstSetup)
            {
                _playerName.text = _player.Nickname;
                _canvasGroup.alpha = 1f;
            }

            UpdateUIValues(_player, isFirstSetup);
        }

        private void UpdateUIValues(Player player, bool isFirstSetup)
        {
            if (_lastHealth != player.Health.CurrentHealth)
            {
                bool isAlive = player.Health.IsAlive;

                if (_lastHealth > player.Health.CurrentHealth)
                {
                    // Show hit received
                    _hitIndicator.alpha = 1f;

                    PlaySound(isAlive ? _hitReceivedSound : _deathSound);
                }

                _lastHealth = player.Health.CurrentHealth;

                _aliveGroup.SetActive(isAlive);
                _deathGroup.SetActive(isAlive == false);

                float healthProgress = _lastHealth / (float)player.Health.MaxHealth;
                _healthProgress.transform.localScale = new Vector3(healthProgress, 1f, 1f);
                _healthProgress.color = _healthGradient.Evaluate(healthProgress);
            }

            if (_lastXP != player.XP)
            {
                _lastXP = player.XP;

                float xpProgress = _lastXP / (float)_progressData.GetLevelData(player.Level).XP;
                _experienceProgress.transform.localScale = new Vector3(xpProgress, 1f, 1f);
            }

            if (_lastLevel != player.Level)
            {
                _levelText.text = $"LVL {player.Level + 1}";

                if (player.Level > 0 && isFirstSetup == false)
                {
                    _levelUpNotification.SetActive(false);
                    _levelUpNotification.SetActive(true);
                    _levelUpNotificationText.text = $"Level {player.Level + 1}";

                    PlaySound(_notificationSound);
                }

                _lastLevel = player.Level;
            }

            if (_lastArea != player.Area)
            {
                // Show Entering area notification
                if (_lastArea != null && player.Area != null && player.Area.ShowEntryNotification)
                {
                    _areaNotification.SetActive(false);
                    _areaNotification.SetActive(true);
                    _areaNotificationText.text = player.Area.Name;

                    PlaySound(_notificationSound);
                }

                _lastArea = player.Area;
                _areaText.text = _lastArea != null ? _lastArea.Name : string.Empty;
            }

            if (_lastCoins != player.Coins)
            {
                _coinsText.text = player.Coins.ToString();
                _lastCoins = player.Coins;
            }

            for (int i = 0; i < player.Abilities.Length; i++)
            {
                _abilities[i].SetProgress(player.Abilities[i].GetProgress());
            }

            _interaction.ShowInteraction(player.Desires.Interactable);
        }

        private void PlaySound(AudioSetup setup, EForceBehaviour forceBehaviour = EForceBehaviour.ForceAny)
        {
            _audioEffect.Play(setup, forceBehaviour);
        }
    }
}
