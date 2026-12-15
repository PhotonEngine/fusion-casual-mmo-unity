using System.Collections.Generic;
using Fusion;
using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a melee-based enemy that can wander, chase targets, and perform close-range attacks.
    /// </summary>
    public class MeleeEnemy : Enemy, IStateMachineOwner
    {
        // PRIVATE MEMBERS

        [Header("States")]
        [SerializeField]
        private WanderState _wanderState;
        [SerializeField]
        private GoToTargetState _goToTargetState;
        [SerializeField]
        private MeleeAttackState _attackState;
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
                if (Blackboard.InAttackRange)
                {
                    _machine.TryActivateState(_attackState);
                }
                else
                {
                    _machine.TryActivateState(_goToTargetState);
                }
            }

            // As a fallback try to wander (wander state has low priority, so it
            // won't be activated unless enemy is doing something unimportant)
            _machine.TryActivateState(_wanderState);
        }

        // IStateMachineOwner INTERFACE

        void IStateMachineOwner.CollectStateMachines(List<IStateMachine> stateMachines)
        {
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
