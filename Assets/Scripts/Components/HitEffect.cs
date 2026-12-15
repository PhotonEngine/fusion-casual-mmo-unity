using System.Collections.Generic;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles visual and audio feedback for agents when they take damage or die.
    /// Applies material effects, spawns blood particles, and plays audio based on hit events.
    /// </summary>
    public class HitEffect : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField]
        private Material _affectedMaterial;
        [SerializeField]
        private Gradient _gradient;
        [SerializeField]
        private ParticleSystem _bloodEffect;
        [SerializeField]
        private Transform _bloodSpawnTransform;
        [SerializeField]
        private float _duration = 0.2f;
        [SerializeField]
        private AudioSetup _hitSpeech;
        [SerializeField]
        private AudioSetup _deathSpeech;

        private Material _materialInstance;
        private float _remainingTime;

        private static List<Renderer> _renderers = new(32);
        private static readonly int _emissionColor = Shader.PropertyToID("_EmissionColor");

        private Agent _agent;

        // MONOBEHAVIOUR

        private void OnEnable()
        {
            _agent = GetComponent<Agent>();
            _agent.Health.HitReceivedRender += OnHitReceived;

            PrepareMaterialInstance();
        }

        private void Update()
        {
            if (_remainingTime <= 0f)
                return;

            _remainingTime -= Time.deltaTime;

            // Calculate progress and update the emission color based on the gradient
            float progress = _remainingTime > 0f ? 1f - _remainingTime / _duration : 1f;
            _materialInstance.SetColor(_emissionColor, _gradient.Evaluate(progress));
        }

        private void OnDisable()
        {
            _agent.Health.HitReceivedRender -= OnHitReceived;
        }

        private void OnDestroy()
        {
            Destroy(_materialInstance);
            _materialInstance = null;
        }

        // PRIVATE METHODS

        private void OnHitReceived(bool isAlive)
        {
            PrepareMaterialInstance();

            if (_materialInstance != null)
            {
                _remainingTime = _duration;
            }

            if (_bloodEffect != null)
            {
                // Spawn blood effect at the specified location
                Instantiate(_bloodEffect, _bloodSpawnTransform.position, Quaternion.identity);
            }

            _agent.Animator.SetTrigger(AnimatorId.Hit);
            _agent.PlaySpeech(isAlive ? _hitSpeech : _deathSpeech);

            if (_agent.HasStateAuthority && _agent is Player player)
            {
                player.CameraShake.PlayShake(2f, 0.5f);
            }
        }

        private void PrepareMaterialInstance()
        {
            if (_materialInstance != null)
                return;

            // Create an instance of the affected material and enable emission
            _materialInstance = Instantiate(_affectedMaterial);
            _materialInstance.EnableKeyword("_EMISSION");

            // Retrieve all renderers in the agent's hierarchy
            GetComponentsInChildren(false, _renderers);

            for (int i = 0; i < _renderers.Count; i++)
            {
                var meshRenderer = _renderers[i];

                // Replace the material only if it matches the affected material
                if (meshRenderer.sharedMaterial == _affectedMaterial)
                {
                    meshRenderer.material = _materialInstance;
                }
            }

            _renderers.Clear();
        }
    }
}
