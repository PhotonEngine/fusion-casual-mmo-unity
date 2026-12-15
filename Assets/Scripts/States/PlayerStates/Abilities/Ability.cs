using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Base class for player abilities.
    /// Abilities are implemented as regular FSM states and can be activated when their cooldown expires.
    /// </summary>
    public class Ability : PlayerStateBehaviour
    {
        // PUBLIC METHODS

        public float Cooldown => _cooldownTimer.RemainingTime(Runner).GetValueOrDefault();

        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Duration of the cooldown in seconds before the ability can be used again.")]
        private float _cooldownDuration = 3f;
        [SerializeField, Tooltip("If true, the ability starts in cooldown state when initialized.")]
        private bool _startDeactivated;

        [Networked]
        private TickTimer _cooldownTimer { get; set; }

        // PUBLIC METHODS

        /// <summary>
        /// Returns the cooldown progress as a value between 0 and 1, where 1 indicates the ability is ready.
        /// </summary>
        public float GetProgress()
        {
            if (Object == null)
                return 0f;

            return 1f - _cooldownTimer.RemainingTime(Runner).GetValueOrDefault() / _cooldownDuration;
        }

        /// <summary>
        /// Sets a custom cooldown duration for the ability.
        /// </summary>
        public void SetCooldown(float cooldown)
        {
            _cooldownTimer = TickTimer.CreateFromSeconds(Runner, cooldown);
        }

        // StateBehaviour INTERFACE

        protected override void OnInitialize()
        {
            if (_startDeactivated && HasStateAuthority)
            {
                SetCooldown(_cooldownDuration);
            }
        }

        protected override bool CanEnterState()
        {
            return _cooldownTimer.ExpiredOrNotRunning(Runner);
        }

        protected override void OnExitState()
        {
            SetCooldown(_cooldownDuration);
        }
    }
}
