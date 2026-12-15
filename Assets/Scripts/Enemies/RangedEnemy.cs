using System.Collections.Generic;
using Fusion;
using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a ranged enemy that wanders around, positions for attack range, and performs ranged attacks.
    /// </summary>
    public class RangedEnemy : Enemy, IStateMachineOwner
    {
        // PRIVATE MEMBERS

        [Header("States")]
        [SerializeField]
        private WanderState _wanderState;
        [SerializeField]
        private GoToAttackRangeState _goToAttackRangeState;
        [SerializeField]
        private RangedAttackState _attackState;
        [SerializeField]
        private HitRecoveryState _hitRecoveryState;

        private AgentBehaviourMachine _machine;

        // Enemy INTERFACE

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                _machine.ForceActivateState<SpawnState>();
            }

            base.Spawned();

            Health.HitReceived += OnHitReceived;
        }

        protected override void OnEnemyUpdate()
        {
            if (Blackboard.Target.IsValid)
            {
                // Prioritize combat states when target is valid
                if (Blackboard.InAttackRange && Blackboard.HasLineOfSight)
                {
                    _machine.TryActivateState(_attackState);
                }
                else
                {
                    _machine.TryActivateState(_goToAttackRangeState);
                }
            }

            // Wander state has lowest priority and only activates when no other states are active
            _machine.TryActivateState(_wanderState);
        }

        // IStateMachineOwner INTERFACE

        void IStateMachineOwner.CollectStateMachines(List<IStateMachine> stateMachines)
        {
            // Initialize the behavior machine with all available states
            var states = GetComponentsInChildren<AgentStateBehaviour>();
            _machine = new AgentBehaviourMachine("AI", this, states);

            stateMachines.Add(_machine);
        }

        // PRIVATE METHODS

        private void OnHitReceived(NetworkId instigator)
        {
            _machine.TryActivateState(_hitRecoveryState);
        }
    }
}
