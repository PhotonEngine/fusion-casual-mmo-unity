using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles the enemy spawn animation and effects sequence.
    /// </summary>
    public class SpawnState : AgentStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Duration of the spawn animation sequence before transitioning to the next state")]
        private float _spawnTime = 0.5f;

        [SerializeField, Tooltip("Sound effect played during the spawn sequence")]
        private AudioSetup _spawnSoundEffect;

        [SerializeField, Tooltip("Voice line or speech played during spawn")]
        private AudioSetup _spawnSpeech;

        [SerializeField, Tooltip("Visual particle effect system played during spawn")]
        private ParticleSystem _spawnParticle;

        // StateBehaviour INTERFACE

        protected override void OnEnterStateRender()
        {
            // Play audio effects if configured
            Owner.PlaySoundEffect(_spawnSoundEffect);
            Owner.PlaySpeech(_spawnSpeech);

            Owner.Animator.SetTrigger(AnimatorId.Respawn);

            if (_spawnParticle != null)
            {
                _spawnParticle.Play();
            }
        }

        protected override void OnFixedUpdate()
        {
            if (Machine.StateTime > _spawnTime)
            {
                Machine.TryDeactivateState(StateId);
            }
        }
    }
}
