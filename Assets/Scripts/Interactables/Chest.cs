using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Networked chest that spawns items from roll tables when opened.
    /// Items are spawned in a pattern around the chest and despawn after a cooldown period.
    /// </summary>
    public class Chest : NetworkBehaviour, IInteractable, IPluginBakedDataProvider<Chest.PluginData>
    {
        // PUBLIC MEMBERS

        public bool IsOpen => _openCooldown.IsRunning;

        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Display name shown to players when interacting")]
        private string _name = "Chest";
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export), Tooltip("Tables that determine which items spawn when the chest is opened")]
        private RollTable[] _rollTables;
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export), Tooltip("Time in seconds before the chest automatically closes")]
        private float _closeAfterTime = 40f;
        [SerializeField]
        private Animator _animator;
        [SerializeField, Tooltip("Audio component for playing chest sounds")]
        private AudioEffect _audioEffect;
        [SerializeField]
        private AudioSetup _openSound;
        [SerializeField]
        private AudioSetup _closeSound;
        [SerializeField]
        private ParticleSystem _openParticle;

        [Networked]
        private TickTimer _openCooldown { get; set;}

        private bool _isOpenLocal;

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            // InterestVisibility deactivates the chest when it leaves the player's area of interest. By default the Animator
            // resets to its default state (closed) when deactivated, which would desync visuals from _isOpenLocal.
            _animator.keepAnimatorStateOnDisable = true;

            // Synchronize the open state with visuals
            _animator.SetBool(AnimatorId.IsOpen, IsOpen);
            _isOpenLocal = IsOpen;
        }

        public override void FixedUpdateNetwork()
        {
            if (_openCooldown.IsRunning && _openCooldown.Expired(Runner))
            {
                _openCooldown = default;
            }
        }

        public override void Render()
        {
            if (_isOpenLocal == IsOpen)
                return;

            _isOpenLocal = IsOpen;

            _animator.SetBool(AnimatorId.IsOpen, IsOpen);

            var sound = IsOpen ? _openSound : _closeSound;
            _audioEffect.Play(sound, EForceBehaviour.ForceAny);

            if (IsOpen && _openParticle != null)
            {
                _openParticle.Play();
            }
        }

        // IInteractable INTERFACE

        string IInteractable.Name      => _name;
        Vector3 IInteractable.Position => transform.position + Vector3.up;

        bool IInteractable.CanInteract(Player player)
        {
            return IsOpen == false;
        }

        void IInteractable.Interact(Player player)
        {
            RPC_Open();
        }

        // IPluginBakedDataProvider<PluginData> INTERFACE

        PluginData IPluginBakedDataProvider<PluginData>.Bake(in PluginBakedDataContext context)
        {
            PluginData pluginData = new PluginData();
            transform.GetPositionAndRotation(out pluginData.Position, out pluginData.Rotation);
            return pluginData;
        }

        // PRIVATE METHODS

        [Rpc(RpcSources.All, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_Open(RpcInfo info = default)
        {
            if (IsOpen)
                return;

            _openCooldown = TickTimer.CreateFromSeconds(Runner, _closeAfterTime);

            // Spawn items in front of the chest
            var forwardPosition = transform.position + transform.forward * 1.5f;

            for (int i = 0; i < _rollTables.Length; i++)
            {
                var rollItem = _rollTables[i].Roll();
                if (rollItem == null)
                    continue;

                // Alternate item positions to the left and right of the chest
                float sideMultiplier = i % 2 == 0 ? i * 0.5f : -i * 0.5f;
                var randomOffset = Random.insideUnitCircle.X0Y() * 0.25f + transform.right * sideMultiplier;

                Runner.Spawn(rollItem, forwardPosition + randomOffset, transform.rotation);
            }
        }

        // DATA STRUCTURES

        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public sealed class PluginData
        {
            [PluginCodeExportSettings(PluginExportOptions.Export)]
            public Vector3 Position;
            [PluginCodeExportSettings(PluginExportOptions.Export)]
            public Quaternion Rotation;
        }
    }
}
