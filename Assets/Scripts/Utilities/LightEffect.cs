using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Controls a light's intensity over time using an animation curve.
    /// Allows for creating pulsing, fading, or custom light patterns through the Unity Inspector.
    /// </summary>
    public class LightEffect : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField]
        private bool _playOnAwake = true;
        [SerializeField]
        private bool _loop = false;
        [SerializeField]
        private AnimationCurve _intensityCurve;
        [SerializeField]
        private float _duration = 5f;

        private bool _isPlaying;
        private Light _light;
        private float _time;
        private float _baseIntensity;

        // PUBLIC METHODS

        public void Play()
        {
            _time = 0f;
            _isPlaying = true;
        }

        // MONOBEHAVIOUR

        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
        }

        private void OnEnable()
        {
            if (_playOnAwake == true)
            {
                Play();
            }
            else
            {
                _isPlaying = false;
                // Set initial intensity based on curve's starting value
                _light.intensity = _baseIntensity * _intensityCurve.Evaluate(0f);
            }
        }

        private void Update()
        {
            if (_isPlaying == false)
                return;

            _time += Time.deltaTime;

            // Calculate current intensity based on normalized time and animation curve
            float progress = Mathf.Clamp01(_time / _duration);
            _light.intensity = _baseIntensity * _intensityCurve.Evaluate(progress);

            if (_time > _duration)
            {
                if (_loop == false)
                {
                    _isPlaying = false;
                }
                else
                {
                    // Reset time while preserving the remainder for smooth looping
                    _time -= _duration;
                }
            }
        }
    }
}
