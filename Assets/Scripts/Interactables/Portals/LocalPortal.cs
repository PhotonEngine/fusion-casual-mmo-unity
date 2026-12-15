using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a portal that teleports players between two points within the same scene.
    /// </summary>
    public class LocalPortal : Portal
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("The destination portal that players will be teleported to when interacting with this portal.")]
        private LocalPortal _targetPortal;

        // Portal INTERFACE

        protected override bool CanInteract()
        {
            return _targetPortal != null;
        }

        protected override void Interact(Player player)
        {
            var portalState = player.StateMachine.GetState<PortalState>();
            portalState.EnterPortal = this;
            portalState.ExitPortal = _targetPortal;

            player.StateMachine.ForceActivateState(portalState.StateId);
        }
    }
}
