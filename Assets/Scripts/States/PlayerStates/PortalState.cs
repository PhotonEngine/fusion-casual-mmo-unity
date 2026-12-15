using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles the portal transition state for players, including spin effects and teleportation logic.
    /// </summary>
    public class PortalState : PlayerStateBehaviour
    {
        // PUBLIC MEMBERS

        public Portal       EnterPortal   { get; set; }
        public LocalPortal  ExitPortal    { get; set; }
        public float        TransferDelay => _minSpinDuration + _teleportEffectDuration;

        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Minimum time the player must spin before entering the portal")]
        private float _minSpinDuration = 0.4f;
        [SerializeField, Tooltip("Duration of the teleport effect after entering the portal")]
        private float _teleportEffectDuration = 0.4f;
        [SerializeField, Tooltip("Initial rotation speed when entering the portal")]
        private float _minSpinSpeed = 500f;
        [SerializeField, Tooltip("Maximum rotation speed reached during the portal effect")]
        private float _maxSpinSpeed = 2000f;

        private float _currentSpinSpeed;
        private bool _enterPortalUsed;

        // PlayerState INTERFACE

        protected override bool CanExitState(AgentStateBehaviour nextState)
        {
            return false;
        }

        protected override void OnEnterState()
        {
            _currentSpinSpeed = _minSpinSpeed;
            _enterPortalUsed = false;
        }

        protected override void OnFixedUpdate()
        {
            // Gradually increase spin speed up to maximum
            _currentSpinSpeed = Mathf.Min(_currentSpinSpeed + _maxSpinSpeed * Runner.DeltaTime, _maxSpinSpeed);
            Owner.Desires.Rotation *= Quaternion.Euler(0f, _currentSpinSpeed * Runner.DeltaTime, 0f);

            // Enter portal after minimum spin duration
            if (_enterPortalUsed == false && Machine.StateTime > _minSpinDuration)
            {
                EnterPortal.Use();
                Owner.VisualRoot.SetActive(false);

                _enterPortalUsed = true;
            }

            // Complete teleport and exit through destination portal
            if (ExitPortal != null && Machine.StateTime > _minSpinDuration + _teleportEffectDuration)
            {
                Owner.VisualRoot.SetActive(true);

                ExitPortal.Use(Owner);

                Machine.ForceDeactivateState(StateId);
            }
        }
    }
}
