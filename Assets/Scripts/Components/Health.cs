using System;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// A common component representing the health system for agents (players and enemies).
    /// Handles health, damage, healing, death, and respawning logic.
    /// </summary>
    public class Health : NetworkBehaviour, IInterestEnter
    {
        // PUBLIC MEMBERS

        public bool  IsAlive       => _currentHealth > 0;
        public bool  IsFinished    => _currentHealth <= 0 && _deathCooldown.Expired(Runner);
        public int   CurrentHealth => _currentHealth;
        public int   MaxHealth     => _baseHealth + _healthPerLevel * (_owner != null ? _owner.Level : 0);

        public Action<bool> HitReceivedRender;
        public Action<NetworkId> HitReceived;

        // PRIVATE MEMBERS

        [Header("Setup")]
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _baseHealth = 100;
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _healthPerLevel = 10;
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private float _deathTime = 2f;

        [Header("References")]
        [SerializeField]
        private Agent _owner;
        [SerializeField]
        private Transform _scalingRoot;
        [SerializeField]
        private GameObject _visualRoot;
        [SerializeField]
        private GameObject _deathRoot;

        [Networked]
        private int _currentHealth { get; set; }
        [Networked]
        private int _hitCount { get; set; }
        [Networked]
        private TickTimer _deathCooldown { get; set; }

        private int _localHitCount;

        // PUBLIC METHODS

        public void TakeHit(int damage, NetworkId instigator)
        {
            if (IsAlive == false)
                return;

            RPC_TakeHit(damage, instigator);

            if (HasStateAuthority == false)
            {
                // To have responsive hit reactions on all clients,
                // hit received is invoked right away.
                HitReceivedRender?.Invoke(_currentHealth - damage > 0);
                _localHitCount++;
            }
        }

        public void Heal(int healAmount)
        {
            if (IsAlive == false)
                return;

            _currentHealth = Mathf.Min(_currentHealth + healAmount, MaxHealth);
        }

        public void Revive()
        {
            _currentHealth = MaxHealth;
            _deathCooldown = default;
        }

        public void SetHealth(int health)
        {
            if (IsAlive == false && health > 0)
            {
                Revive();
            }

            _currentHealth = health;
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                // Initialize health on spawn
                Revive();
            }

            _localHitCount = _hitCount;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            HitReceived = null;
            HitReceivedRender = null;
        }

        public override void Render()
        {
            var interpolator = new NetworkBehaviourBufferInterpolator(this);

            // Hits and other health changes should be displayed based on interpolated values
            // to match other interpolated visuals (animations, movement)
            int interpolatedHealth = interpolator.Int(nameof(_currentHealth));
            int interpolatedHitCount = interpolator.Int(nameof(_hitCount));

            bool isAlive = interpolatedHealth > 0;

            _visualRoot.SetActive(isAlive);
            _deathRoot.SetActive(isAlive == false);

            // Trigger visual feedback if a hit is detected
            if (_localHitCount < interpolatedHitCount)
            {
                HitReceivedRender?.Invoke(isAlive);
                _localHitCount = interpolatedHitCount;
            }
        }

        // MONOBEHAVIOUR

        private void Awake()
        {
            _deathRoot.SetActive(false);
        }

        // IInterestEnter INTERFACE

        void IInterestEnter.InterestEnter(PlayerRef player)
        {
            _localHitCount = _hitCount;
        }

        // PRIVATE METHODS

        [Rpc(RpcSources.All, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_TakeHit(int damage, NetworkId instigator, RpcInfo info = default)
        {
            if (Runner.HasCustomPlugin == true)
            {
                // The damage is already processed by the server plugin, only hit callback is triggered.
                HitReceived?.Invoke(instigator);
                return;
            }

            if (IsAlive == false)
                return;

            _currentHealth -= damage;
            _hitCount++;

            if (IsAlive == false)
            {
                // Entity died, let's start death cooldown
                _currentHealth = 0;
                _deathCooldown = TickTimer.CreateFromSeconds(Runner, _deathTime);

                RPC_ConfirmKill(info.Source);
            }

            HitReceived?.Invoke(instigator);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ConfirmKill([RpcTarget] PlayerRef instigatorRef)
        {
            if (Runner.TryGetPlayerObject(instigatorRef, out var instigator) == false)
                return;

            if (instigator.TryGetBehaviour(out Player player) == true)
            {
                player.OnKillConfirmed(_owner);
            }
        }
    }
}
