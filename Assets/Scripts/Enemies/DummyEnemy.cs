using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Fusion.Addons.FSM;

namespace FusionCasualMMO
{
    /// <summary>
    /// A basic enemy that does not attack players, wanders around and flees when scared.
    /// </summary>
    public class DummyEnemy : Enemy, IStateMachineOwner
    {
        // PRIVATE MEMBERS

        [Header("States")]
        [SerializeField]
        private WanderState _wanderState;
        [SerializeField]
        private HitRecoveryState _hitRecoveryState;
        [SerializeField]
        private FleeState _fleeState;

        [Header("AI Setup")]
        private float _fearAmountToFlee = 0.2f;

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
            // Check fear level to determine if enemy should flee
            if (Blackboard.Fear >= _fearAmountToFlee)
            {
                _machine.TryActivateState(_fleeState);
            }
            else
            {
                _machine.TryDeactivateState(_fleeState);
            }

            // As a fallback try to wander (wander has low priority, so it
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
            // Enter hit recovery state when damaged
            _machine.TryActivateState(_hitRecoveryState);

            // If we know who hit us, set them as target and increase fear
            if (instigator.IsValid)
            {
                Blackboard.Target = instigator;
                Blackboard.Fear = 1f;
            }
        }
    }
}
