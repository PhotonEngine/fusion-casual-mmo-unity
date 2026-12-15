using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// State that makes an enemy wait for a random duration before transitioning to the next state.
    /// Can be used for idle periods, cooldowns, or creating natural pauses in enemy behavior.
    /// </summary>
    public class WaitState : EnemyStateBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Minimum time in seconds the enemy will wait before transitioning")]
        private float _minWaitTime = 1f;
        [SerializeField, Tooltip("Maximum time in seconds the enemy will wait before transitioning. Set to 0 for indefinite wait.")]
        private float _maxWaitTime = 3f;
        [SerializeField, Tooltip("Name of the animator boolean parameter to toggle during wait state")]
        private string _waitAnimatorBool;

        private float _waitTime;

        // StateBehaviour INTERFACE

        protected override void OnEnterState()
        {
            // Calculate random wait duration if max wait time is set
            if (_maxWaitTime > 0f)
            {
                _waitTime = Random.Range(_minWaitTime, _maxWaitTime);
            }

            Owner.StopMovement(true);
        }

        protected override void OnFixedUpdate()
        {
            // Transition out of state after wait duration if max wait time is set
            if (_maxWaitTime > 0f && Machine.StateTime >= _waitTime)
            {
                Machine.TryDeactivateState(StateId);
            }
        }

        protected override void OnEnterStateRender()
        {
            if (_waitAnimatorBool.HasValue())
            {
                Owner.Animator.SetBool(_waitAnimatorBool, true);
            }
        }

        protected override void OnExitStateRender()
        {
            if (_waitAnimatorBool.HasValue())
            {
                Owner.Animator.SetBool(_waitAnimatorBool, false);
            }
        }
    }
}
