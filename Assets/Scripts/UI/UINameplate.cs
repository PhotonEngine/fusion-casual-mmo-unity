using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Component that handle showing nicknames above agents (players and enemies)
    /// </summary>
    public class UINameplate : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [Header("Setup")]
        [SerializeField]
        private float _maxDistance = 40f;
        [SerializeField]
        private Gradient _healthGradient;
        [SerializeField]
        private float _fadeDuration = 0.3f;

        [Header("References")]
        [SerializeField]
        private Agent _owner;
        [SerializeField]
        private CanvasGroup _canvasGroup;
        [SerializeField]
        private TextMeshProUGUI _nameText;
        [SerializeField]
        private TextMeshProUGUI _levelText;
        [SerializeField]
        private Image _healthProgress;
        [SerializeField]
        private CanvasGroup _warningGroup;
        [SerializeField]
        private TextMeshProUGUI _priorityText;

        private Transform _cameraTransform;

        private bool _isVisible;
        private float _visibilityCheckCooldown;
        private int _lastHealth = -1;
        private int _lastLevel = -1;
        private int _lastPriority = -1;

        private Coroutine _fadeCoroutine;

        // PUBLIC METHODS

        public void SetName(string name)
        {
            _nameText.text = name;
        }

        // MONOBEHAVIOUR

        private void Awake()
        {
            if (Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

            if (Application.isEditor == false && _priorityText != null)
            {
                _priorityText.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            SetVisible(false, true);

            if (_warningGroup != null)
            {
                _warningGroup.alpha = 0f;
            }
        }

        private void LateUpdate()
        {
            if (_isVisible == true)
            {
                if (_owner.Object == null)
                {
                    // Owner no longer valid
                    SetVisible(false, true);
                    return;
                }

                UpdateUI();
            }

            _visibilityCheckCooldown -= Time.deltaTime;

            if (_visibilityCheckCooldown < 0f)
            {
                _visibilityCheckCooldown = 1f;

                if (_owner.Object == null)
                    return;

                var directionFromCamera = transform.position - _cameraTransform.position;

                float sqrDistance = Vector3.SqrMagnitude(directionFromCamera);
                sqrDistance += _isVisible ? -1f : 0f; // Prevent flicking at max distance

                if (sqrDistance > _maxDistance * _maxDistance)
                {
                    SetVisible(false);
                    return;
                }

                if (Vector3.Dot(directionFromCamera, _cameraTransform.forward) < 0f)
                {
                    // Nameplate is behind camera
                    SetVisible(false);
                    return;
                }

                SetVisible(true);
            }
        }

        // PRIVATE METHODS

        private void SetVisible(bool visible, bool immediate = false)
        {
            if (_isVisible == visible && immediate == false)
                return;

            _isVisible = visible;

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }

            float targetAlpha = visible ? 1f : 0f;

            if (immediate)
            {
                _canvasGroup.alpha = targetAlpha;
            }
            else
            {
                _fadeCoroutine = StartCoroutine(Fade_Coroutine(targetAlpha, _fadeDuration));
            }
        }

        private void UpdateUI()
        {
            // Rotate nameplate toward camera
            if (_cameraTransform != null)
            {
                transform.rotation = _cameraTransform.rotation;
            }

            if (_lastHealth != _owner.Health.CurrentHealth)
            {
                _lastHealth = _owner.Health.CurrentHealth;

                float healthProgress = _lastHealth / (float)_owner.Health.MaxHealth;
                _healthProgress.transform.localScale = new Vector3(healthProgress, 1f, 1f);
                _healthProgress.color = _healthGradient.Evaluate(healthProgress);
            }

            if (Application.isEditor && _lastPriority != _owner.SendPriorityByDistance.CurrentPriority)
            {
                _lastPriority = _owner.SendPriorityByDistance.CurrentPriority;

                if (_priorityText != null)
                {
                    _priorityText.text = $"Priority {_lastPriority}";
                }
            }

            // For enemies we show only base level. Actual level is scaled with
            // player count in the area and is hidden from players.
            var enemy = _owner as Enemy;
            int level = enemy != null ? enemy.BaseLevel : _owner.Level;
            if (_lastLevel != level)
            {
                _lastLevel = level;
                _levelText.text = $"LVL {level + 1}";
            }

            if (_warningGroup != null)
            {
                float targetAlpha = enemy != null && enemy.Blackboard.Target.IsValid ? 1f : 0f;
                _warningGroup.alpha = Mathf.Lerp(_warningGroup.alpha, targetAlpha, Time.deltaTime * 2f);
            }
        }

        private IEnumerator Fade_Coroutine(float targetAlpha, float duration)
        {
            float startAlpha = _canvasGroup.alpha;
            float time = 0f;

            while (time < duration)
            {
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, time / duration);
                time += Time.deltaTime;
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;
        }
    }
}
