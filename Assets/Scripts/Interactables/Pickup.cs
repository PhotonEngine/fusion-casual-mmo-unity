using Fusion;
using UnityEasing;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Base class for collectible items in the game world.
    /// </summary>
    public abstract class Pickup : NetworkBehaviour, IInteractable
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Display name shown to players when interacting")]
        private string _name;
        [SerializeField, Tooltip("Duration of the fly-in animation when the pickup spawns")]
        private float _flyInDuration = 0.2f;
        [SerializeField, Tooltip("Height above ground where the pickup starts its fly-in animation")]
        private float _flyInHeight = 1.5f;
        [SerializeField, Tooltip("Easing function used for the fly-in animation")]
        private Ease _flyInEase = Ease.OutSine;
        [SerializeField, Tooltip("Sound effect played when the pickup is collected")]
        private AudioSetup _pickupSound;
        [SerializeField, Tooltip("Visual representation of the pickup that will be animated")]
        private Transform _pickupVisual;
        [SerializeField, Tooltip("Time in seconds before the pickup despawns. Set to 0 for infinite lifetime")]
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        private float _lifetime = 45f;

        [Networked]
        private NetworkBool _isActive { get; set; }
        [Networked]
        private TickTimer _despawnTimer { get; set; }

        private Vector3 _flyInPosition;
        private float _flyInTime;

        // PUBLIC METHODS

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                _isActive = true;

                if (_lifetime > 0f)
                {
                    _despawnTimer = TickTimer.CreateFromSeconds(Runner, _lifetime);
                }
            }

            // Initialize fly-in animation
            _flyInPosition = transform.position + Vector3.up * _flyInHeight;
            _flyInTime = 0f;
        }

        public override void FixedUpdateNetwork()
        {
            if (_despawnTimer.Expired(Runner))
            {
                Runner.Despawn(Object);
            }
        }

        public override void Render()
        {
            // Synchronize visual with network state.
            if (_isActive != _pickupVisual.gameObject.activeSelf)
            {
                _pickupVisual.gameObject.SetActive(_isActive);
            }

            if (_flyInTime > _flyInDuration)
                return;

            _flyInTime += Time.deltaTime;

            // Update fly-in animation position
            if (_flyInTime > _flyInDuration)
            {
                _pickupVisual.position = transform.position;
            }
            else
            {
                float progress = _flyInTime / _flyInDuration;
                _pickupVisual.position = Vector3.Lerp(_flyInPosition, transform.position, _flyInEase.Get(progress));
            }
        }

        // IInteractable INTERFACE

        string IInteractable.Name      => _name;
        Vector3 IInteractable.Position => transform.position;

        bool IInteractable.CanInteract(Player player)
        {
            if (Object == null)
                return false;

            return _isActive && CanPickup(player);
        }

        void IInteractable.Interact(Player player)
        {
            if (CanPickup(player) == false)
                return;

            RPC_RequestCollect();

            // Play effects immediately for better responsiveness
            player.PlaySoundEffect(_pickupSound);

            // Modify isActive even on proxies to make pickup inactive right away
            _isActive = false;
        }

        // PROTECTED METHODS

        protected abstract bool CanPickup(Player player);
        protected abstract void ApplyPickup(Player player);

        // PRIVATE METHODS

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestCollect(RpcInfo info = default)
        {
            if (_isActive == false)
                return;

            _isActive = false;

            // Keep object alive briefly to ensure effects and RPCs complete
            _despawnTimer = TickTimer.CreateFromSeconds(Runner, 1.5f);

            // Send collection confirmation only to the collecting player
            RPC_PickupCollected(info.Source);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PickupCollected([RpcTarget] PlayerRef playerRef)
        {
            var playerObject = Runner.GetPlayerObject(playerRef);
            var player = playerObject != null ? playerObject.GetComponent<Player>() : null;

            if (player != null)
            {
                ApplyPickup(player);
            }
        }
    }
}
