using System;
using Fusion.Addons.FSM;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Agent behaviour that should be placed on GameObject in Agent hierarchy
    /// - inherits from standard NetworkBehaviour so standard networked properties can be used
    /// </summary>
    public class AgentStateBehaviour  : StateBehaviour<AgentStateBehaviour>
    {
        [HideInInspector]
        public Agent Owner;

        public override string Name => GetType().Name;
    }

    /// <summary>
    /// Plain class to be used as potential sub-states
    /// - does not inherit from NetworkBehaviour, create reference for parent AgentStateBehaviour and store networked properties there
    /// </summary>
    [Serializable]
    public class AgentState : State<AgentState>
    {
        [HideInInspector]
        public Agent Owner;
        [HideInInspector]
        public AgentStateBehaviour ParentState;
    }

    /// <summary>
    /// FSM machine to operate with AgentStateBehaviours
    /// </summary>
    public class AgentBehaviourMachine : StateMachine<AgentStateBehaviour>
    {
        public AgentBehaviourMachine(string name, Agent owner, params AgentStateBehaviour[] states) : base(name, states)
        {
            for (int i = 0; i < states.Length; i++)
            {
                var state = states[i];
                state.Owner = owner;
            }
        }
    }

    /// <summary>
    /// FSM machine to operate with AgentStates plain classes, can be used as child machine
    /// </summary>
    public class AgentStateMachine : StateMachine<AgentState>
    {
        public AgentStateMachine(string name, Agent owner, AgentStateBehaviour parentState, params AgentState[] states) : base(name, states)
        {
            for (int i = 0; i < states.Length; i++)
            {
                var state = states[i];

                state.Owner = owner;
                state.ParentState = parentState;
            }
        }
    }
}
