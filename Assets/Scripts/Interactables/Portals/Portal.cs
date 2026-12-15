using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Abstract base class for all portal interactable objects in the game.
    /// Handles networked teleportation with visual and audio effects.
    /// </summary>
    public abstract class Portal : NetworkBehaviour, IInteractable
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("The transform representing the exit point of the portal")]
        private Transform _exitTransform;
        [SerializeField, Tooltip("Radius around the exit point where players can be randomly teleported")]
        private float _exitRadius = 0.5f;
        [SerializeField, Tooltip("Transform defining the interaction point for player interaction")]
        private Transform _interactionTransform;
        [SerializeField, Tooltip("Display name shown to players when interacting with the portal")]
        private string _interactionName = "Use Portal";
        [SerializeField, Tooltip("Particle system for the portal's ambient visual effect")]
        private ParticleSystem _portalParticles;
        [SerializeField, Tooltip("Audio effect played when teleporting through the portal")]
        private AudioEffect _teleportAudioEffect;
        [SerializeField, Tooltip("Particle effect played during the teleportation")]
        private ParticleSystem _teleportParticleEffect;

        [Networked]
        private int _teleportCount { get; set; }

        private int _visibleTeleportCount;
        private int _localUseCount;

        // PUBLIC METHODS

        public void Use(Player playerToTeleport = null)
        {
            // Increment teleport count even without state authority.
            // This acts as a state prediction and is safe in this case
            // as there won't be frequent state updates on this object.
            _teleportCount++;

            if (playerToTeleport != null)
            {
                var randomPositionOffset = Random.insideUnitCircle * _exitRadius;
                var position = _exitTransform.position + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);

                playerToTeleport.Teleport(position, _exitTransform.rotation);
            }

            if (HasStateAuthority == false)
            {
                RPC_Use();
            }

            // Save local usage count to resolve usage before Spawned callback.
            _localUseCount++;
        }

        // IInteractable INTERFACE

        string IInteractable.Name      => _interactionName;
        Vector3 IInteractable.Position => _interactionTransform.position;

        bool IInteractable.CanInteract(Player player)
        {
            return CanInteract();
        }

        void IInteractable.Interact(Player player)
        {
            Interact(player);
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            if (_localUseCount <= 0)
            {
                // Portals can be used even before Spawned is called.
                // Synchronize the visible count only when there is no local use yet
                // otherwise spawn effect wouldn't be shown.
                _visibleTeleportCount = _teleportCount;
            }
        }

        public override void Render()
        {
            if (_visibleTeleportCount < _teleportCount)
            {
                _portalParticles.Clear();
                _teleportAudioEffect.Play(EForceBehaviour.ForceAny);
                _teleportParticleEffect.Play();
            }

            _visibleTeleportCount = _teleportCount;
        }

        // PROTECTED METHODS

        protected abstract bool CanInteract();

        protected abstract void Interact(Player player);

        // PRIVATE METHODS

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Use()
        {
            _teleportCount++;
        }

        // DEBUG

        private void OnDrawGizmosSelected()
        {
            if (_exitTransform != null)
            {
                Gizmos.DrawWireSphere(_exitTransform.position, _exitRadius);
            }
        }
    }
}
