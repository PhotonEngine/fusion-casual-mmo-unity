using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Structure holding player input.
    /// </summary>
    public struct GameplayInput
    {
        public Vector2 LookRotation;
        public Vector2 LookPointerDelta; // Look pointer is used for moving ultimate ability
        public Vector2 RawMoveDirection;
        public bool Jump;
        public bool Walk;
        public bool Interact;

        public int AbilityButton;
        public int AbilityIndex => AbilityButton - 1;

        public Vector3 GetMoveDirection()
        {
            // Calculate correct move direction based on look
            var lookRotation = Quaternion.Euler(0f, LookRotation.y, 0f);
            return lookRotation * new Vector3(RawMoveDirection.x, 0f, RawMoveDirection.y);
        }
    }

    /// <summary>
    /// PlayerInput handles accumulating player input from Unity.
    /// </summary>
    public sealed class PlayerInput : NetworkBehaviour, IAfterTick
    {
        // PUBLIC MEMBERS

        public GameplayInput CurrentInput    => _input;
        public Vector2       LookAngleLimit  => _lookAngleLimit;

        // PRIVATE MEMBERS

        [SerializeField]
        private Vector2 _lookAngleLimit = new (20f, 50f);

        private GameplayInput _input;
        private InputActions _inputActions;
        private bool _blockRotation;

        private bool _moveResetPending;
        private Vector2 _previousPointerDelta;

        // PUBLIC METHODS

        public void ResetLookRotation(bool frontFacing = false)
        {
            if (frontFacing)
            {
                // Camera facing the player at the lowest possible position
                _input.LookRotation = new (_lookAngleLimit.x, transform.rotation.eulerAngles.y + 180f);
            }
            else
            {
                // Look from behind in the middle of the angle limit
                _input.LookRotation = new ((_lookAngleLimit.x + _lookAngleLimit.y) * 0.5f, transform.rotation.eulerAngles.y);
            }

            _blockRotation = false;
        }

        public void OverrideLookRotation(Vector2 lookRotation)
        {
            _input.LookRotation = ClampLookRotation(lookRotation);
        }

        public void TriggerAbility(int ability)
        {
            _input.AbilityButton = ability;
        }

        public void TriggerInteraction()
        {
            _input.Interact = true;
        }

        public void OverrideInput(GameplayInput input)
        {
            _input = input;
        }

        // MONOBEHAVIOUR

        private void OnEnable()
        {
            _inputActions ??= new InputActions();
            _inputActions.Enable();
        }

        private void Update()
        {
            // Accumulate input only if the cursor is locked.
            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            if (_moveResetPending)
            {
                _input.RawMoveDirection = default;
                _input.LookPointerDelta = default;

                _moveResetPending = false;
            }

            // Accumulate input from Keyboard/Mouse. Input accumulation is mandatory (at least for look rotation here) as Update can be
            // called multiple times before next FixedUpdateNetwork is called - common if rendering speed is faster than Fusion simulation.

            var pointerDelta = _inputActions.Player.Look.ReadValue<Vector2>();

            #if UNITY_WEBGL && !UNITY_EDITOR
                if (Application.isMobilePlatform == false)
                {
                    if (Mathf.Abs(pointerDelta.x) > 40 || Mathf.Abs(pointerDelta.y) > 40)
                    {
                        // Prevent glitch in Chrome with high polling mice where cursor jumps rapidly from time to time
                        pointerDelta = _previousPointerDelta;
                    }
                    else
                    {
                        // Sensitivity in WebGL builds on desktop is much higher for some reason, decrease it
                        pointerDelta *= 0.8f;
                    }
                }
            #endif

            _previousPointerDelta = pointerDelta;
            _input.LookPointerDelta += pointerDelta;

            if (_blockRotation == false)
            {
                var lookDelta = new Vector2(-pointerDelta.y, pointerDelta.x);
                _input.LookRotation = ClampLookRotation(_input.LookRotation + lookDelta);
            }

            var moveDirection = _inputActions.Player.Move.ReadValue<Vector2>();
            _input.RawMoveDirection = moveDirection.normalized;


            if (_inputActions.Player.Fire1.WasPressedThisFrame())
            {
                _input.AbilityButton = 1;
            }
            else if (_inputActions.Player.Fire2.WasPressedThisFrame())
            {
                _input.AbilityButton = 2;
            }
            else if (_inputActions.Player.Fire3.WasPressedThisFrame())
            {
                _input.AbilityButton = 3;
            }

            _input.Jump |= _inputActions.Player.Jump.IsPressed();
            _input.Walk |= _inputActions.Player.Walk.IsPressed();
            _input.Interact |= _inputActions.Player.Interact.WasPressedThisFrame();
        }

        private void OnDisable()
        {
            _inputActions.Disable();
        }

        // IAfterTick INTERFACE

        void IAfterTick.AfterTick()
        {
            // Reset input after it was used to detect changes correctly again
            // Reset one-time actions right away
            _input.Jump = false;
            _input.Walk = false;
            _input.Interact = false;
            _input.AbilityButton = 0;

            // Move and look pointer reset will be done in next Update.
            // It can happen that FUN will be called multiple times (in case of low FPS)
            // and we do not want to stop movement after the first FUN loop.
            _moveResetPending = true;
        }

        // PRIVATE METHODS

        private Vector2 ClampLookRotation(Vector2 lookRotation)
        {
            lookRotation.x = Mathf.Clamp(lookRotation.x, _lookAngleLimit.x, _lookAngleLimit.y);
            return lookRotation;
        }
    }
}
