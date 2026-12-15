using Fusion;
using Fusion.Addons.FSM;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Base class for all agents in the game, including players and enemies.
    /// Provides shared functionality such as health, movement, state management, sensors, and audio effects.
    /// </summary>
    public abstract class Agent : ContextBehaviour<SceneContext>
    {
        // PUBLIC MEMBERS

        public SimpleKCC               KCC                     => _kcc;
        public Health                  Health                  => _health;
        public Animator                Animator                => _animator;
        public StateMachineController  StateMachineController  => _stateMachineController;
        public SendPriorityByDistance  SendPriorityByDistance  => _sendPriorityByDistance;

        public abstract int            Level                   { get; }

        [Networked]
        public int                     AreaId                  { get; set;} = -1;
        public Area                    Area                    => Context.AreaManager.GetArea(AreaId);

        // PRIVATE MEMBERS

        [Header("Components")]
        [SerializeField]
        private SimpleKCC _kcc;
        [SerializeField]
        private Health _health;
        [SerializeField]
        private Animator _animator;
        [SerializeField]
        private StateMachineController _stateMachineController;
        [SerializeField]
        private SendPriorityByDistance _sendPriorityByDistance;

        [Header("Sensors")]
        [SerializeField]
        private Sensor[] _sensors;

        [Header("Audio")]
        [SerializeField]
        private AudioEffect[] _speechAudioEffects;
        [SerializeField]
        private AudioEffect[] _sfxAudioEffects;

        // PUBLIC METHODS

        public void PlaySpeech(AudioSetup speechSetup, EForceBehaviour forceBehaviour = EForceBehaviour.ForceAny)
        {
            _speechAudioEffects.PlaySound(speechSetup, forceBehaviour);
        }

        public void PlaySoundEffect(AudioSetup effectSetup, EForceBehaviour forceBehaviour = EForceBehaviour.ForceSameSetup)
        {
            _sfxAudioEffects.PlaySound(effectSetup, forceBehaviour);
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            for (int i = 0; i < _sensors.Length; i++)
            {
                _sensors[i].Owner = this;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (KCC.Position.y < -20 && Health.IsAlive)
            {
                Debug.LogWarning($"{gameObject.name}'s Y position is below -20 threshold, let's kill it", gameObject);
                Health.TakeHit(2000, default);
            }
        }

        // PROTECTED METHODS

        protected void ProcessSensors()
        {
            for (int i = 0; i < _sensors.Length; i++)
            {
                var sensor = _sensors[i];

                if (sensor.enabled == false)
                    continue;

                sensor.Process(Runner);
            }
        }
    }
}
