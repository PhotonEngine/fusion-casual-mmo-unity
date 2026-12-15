using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a tornado object that spawns near the player, moves around and applies damage to all objects within a radius when active.
    /// The main logic of Tornado is implemented in the Fusion Server Plugin solution, check details in Fusion Casual MMO web documentation under the "Server Plugin" section.
    /// The properties of Tornado are set on a prefab and then baked for the plugin.
    /// This script only updates the visual effects of the tornado.
    /// </summary>
    public class Tornado : NetworkBehaviour
    {
        // PUBLIC MEMBERS

        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float MoveSpeed = 5.0f;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float ActivationTime = 20.0f;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float Duration = 10.0f;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float Cooldown = 30.0f;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public int DamageMin = 2;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public int DamageMax = 20;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float RadiusMin = 1.0f;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float RadiusMax = 5.0f;
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float TickPeriod = 1.0f;

        public ParticleSystem Effect;

        [Networked]
        public PlayerRef Target { get; private set; }
        [Networked]
        public bool IsActive { get; private set; }

        // PRIVATE MEMBERS

        private bool _isSpawned;
        private bool _localIsActive;

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            _isSpawned = true;

            RefreshLocalState(IsActive, true);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _isSpawned = false;
        }

        public override void Render()
        {
            RefreshLocalState(IsActive, false);
        }

        // MonoBehaviour INTERFACE

        private void OnEnable()
        {
            RefreshLocalState(_isSpawned && IsActive, true);
        }

        // PRIVATE METHODS

        private void RefreshLocalState(bool isActive, bool forceRefresh)
        {
            if (forceRefresh == false && _localIsActive == isActive)
                return;

            _localIsActive = isActive;

            if (_localIsActive == true)
            {
                Effect.Play(true);
            }
            else
            {
                Effect.Stop(true);
            }
        }
    }
}
