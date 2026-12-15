using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Base class for all sensors in the game. Sensors are components that detect and process specific conditions
    /// for their owner (Agent) at configurable intervals.
    /// </summary>
    public abstract class Sensor : MonoBehaviour
    {
        // PUBLIC MEMBERS

        public Agent Owner { get; set; }

        // PRIVATE MEMBERS

        [SerializeField, Tooltip("How long it takes for this sensor to be processed again. 0 means sensor will be processed each tick.")]
        private float _updateTime = 0f;

        private float _updateCooldown;

        // PUBLIC METHODS

        /// <summary>
        /// Processes the sensor if the cooldown has elapsed. Called by the Agent during network updates.
        /// </summary>
        public void Process(NetworkRunner runner)
        {
            _updateCooldown -= runner.DeltaTime;

            if (_updateCooldown <= 0f)
            {
                // Set cooldown before OnProcess call in case manual SetCooldown will be called.
                _updateCooldown = _updateTime;
                OnProcess(runner);
            }
        }

        /// <summary>
        /// Manually sets the sensor's cooldown timer. Useful for temporarily modifying processing frequency.
        /// </summary>
        /// <param name="cooldown">Time in seconds before next processing</param>
        public void SetCooldown(float cooldown)
        {
            _updateCooldown = cooldown;
        }

        // PROTECTED METHODS

        /// <summary>
        /// Called when the sensor's cooldown has elapsed. Implement specific sensor logic in derived classes.
        /// </summary>
        protected abstract void OnProcess(NetworkRunner runner);
    }

    /// <summary>
    /// Base class for sensors that are specifically attached to Enemy agents.
    /// </summary>
    public abstract class EnemySensor : Sensor
    {
        public new Enemy Owner => base.Owner as Enemy;
    }

    /// <summary>
    /// Base class for sensors that are specifically attached to Player agents.
    /// </summary>
    public abstract class PlayerSensor : Sensor
    {
        public new Player Owner => base.Owner as Player;
    }
}
