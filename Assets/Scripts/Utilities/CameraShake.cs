using Unity.Cinemachine;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Controls camera shake effects using Cinemachine's noise system. Allows for customizable shake intensity
    /// and duration with a configurable falloff curve.
    /// </summary>
    [RequireComponent(typeof(CinemachineBasicMultiChannelPerlin))]
    public class CameraShake : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Controls how the shake intensity changes over time")]
        private AnimationCurve _shakeCurve;

        private CinemachineBasicMultiChannelPerlin _perlinEffect;
        private float _startAmplitude;
        private float _time;
        private float _duration;

        // PUBLIC METHODS

        /// <summary>
        /// Triggers a camera shake effect with the specified intensity and duration.
        /// </summary>
        /// <param name="amplitude">Maximum intensity of the shake effect</param>
        /// <param name="duration">How long the shake effect should last in seconds</param>
        public void PlayShake(float amplitude, float duration)
        {
            _time = 0f;
            _startAmplitude = amplitude;
            _duration = duration;
        }

        // MONOBEHAVIOUR

        private void Awake()
        {
            _perlinEffect = GetComponent<CinemachineBasicMultiChannelPerlin>();
        }

        private void Update()
        {
            if (_duration == 0f)
                return; // No shake active

            _time += Time.deltaTime;

            if (_time <= _duration)
            {
                // Calculate current shake intensity based on the animation curve
                float progress = _time / _duration;
                _perlinEffect.AmplitudeGain = _shakeCurve.Evaluate(progress) * _startAmplitude;
            }
            else
            {
                // Reset shake effect when duration is complete
                _perlinEffect.AmplitudeGain = 0f;
                _duration = 0f;
            }
        }
    }
}
