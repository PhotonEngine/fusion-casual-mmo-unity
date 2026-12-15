using System.Collections.Generic;
using UnityEngine;
using Fusion;
using Fusion.Addons.FSM;
using Unity.Cinemachine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Stores player intentions for movement, interaction, and other actions.
    /// </summary>
    public class PlayerDesires
    {
        public Vector3       MoveVelocity;
        public Quaternion    Rotation;
        public bool          Jump;
        public bool          Interact;
        public IInteractable Interactable;

        public void Reset()
        {
            MoveVelocity = Vector3.zero;
            Jump = false;
            Interact = false;
        }
    }

    /// <summary>
    /// Main script for the player character, handling movement, abilities, animations, and camera control.
    /// </summary>
    public sealed partial class Player : Agent, IStateMachineOwner, IInterestEnter
    {
        // PUBLIC MEMBERS

        public string                Nickname      => _nickname;
        public PlayerInput           Input         => _playerInput;
        public GameObject            VisualRoot    => _visualRoot;

        public AgentBehaviourMachine StateMachine  => _stateMachine;
        public PlayerDesires         Desires       { get; private set; } = new();
        public Ability[]             Abilities     => _abilities;
        public CameraShake           CameraShake   => _cameraShake;

        public bool                  HasPlayerData { get; private set; }
        public override int          Level         => _level;
        public int                   XP            => _xp;
        public int                   Coins         => _coins;

        // PRIVATE MEMBERS

        [Header("Components")]
        [SerializeField]
        private PlayerInput _playerInput;

        [Header("References")]
        [SerializeField]
        private UINameplate _nameplate;
        [SerializeField]
        private Ability[] _abilities;
        [SerializeField]
        private GameObject _playerCircle;
        [SerializeField]
        private GameObject _visualRoot;

        [Header("Movement Setup")]
        [SerializeField]
        private float _jumpImpulse = 10f;
        [SerializeField]
        private float _upGravity = -25f;
        [SerializeField]
        private float _downGravity = -40f;
        [SerializeField]
        private float _groundAcceleration = 55f;
        [SerializeField]
        private float _groundDeceleration = 25f;
        [SerializeField]
        private float _airAcceleration = 25f;
        [SerializeField]
        private float _airDeceleration = 1.3f;

        [Header("Camera")]
        [SerializeField]
        private Transform _cameraHandle;
        [SerializeField]
        private Vector2 _cameraDistanceRange = new (-10f, -15f);
        [SerializeField]
        private float _cameraRotationChangeSpeed = 12f;
        [SerializeField]
        private float _cameraPositionChangeSpeed = 8f;
        [SerializeField]
        private float _cameraZoomChangeSpeed = 8f;
        [SerializeField]
        private CameraShake _cameraShake;

        [Header("Sounds")]
        [SerializeField]
        private AudioSetup _jumpSpeech;
        [SerializeField]
        private AudioClip _landAudioClip;

        [Header("Progress")]
        [SerializeField, PluginCodeExportSettings(PluginExportOptions.Export)]
        private ProgressData _progressData;
        [SerializeField]
        private ParticleSystem _levelUpEffect;
        [SerializeField]
        private AudioSetup _levelUpSound;

        [Networked, Capacity(24), OnChangedRender(nameof(OnNicknameChanged))]
        private string _nickname { get; set; }
        [Networked, OnChangedRender(nameof(OnJumpingChanged))]
        private NetworkBool _isJumping { get; set; }

        private Vector3 _moveVelocity;

        private Vector3 _cameraPosition;
        private Quaternion _cameraRotation;

        // Some properties can be controlled by the plugin exclusively when the custom plugin is involved.
        // The 'PluginAuthority = true' ensures that clients cannot cheat level or xp by simply modifying the value.
        [Networked(PluginAuthority = true, AllowPrediction = false)]
        private int _level { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false)]
        private int _xp { get; set; }
        [Networked]
        private int _coins { get; set;}

        private AgentBehaviourMachine _stateMachine;

        private int _lastVisibleLevel;

        // PUBLIC METHODS

        public void AddCoins(int coins)
        {
            _coins += coins;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            // Reset KCC position and rotation
            KCC.SetPosition(position);
            KCC.SetLookRotation(rotation);
            Desires.Rotation = rotation;

            // Reset camera and input
            Input.ResetLookRotation(true);
            _cameraRotation = Quaternion.Euler(_playerInput.CurrentInput.LookRotation.x, _playerInput.CurrentInput.LookRotation.y, 0f);
            _cameraPosition = position;
        }

        public PlayerTransferData GetPlayerData()
        {
            float[] abilityCooldowns = new float[_abilities.Length];

            for (int i = 0; i < _abilities.Length; i++)
            {
                abilityCooldowns[i] = _abilities[i].Cooldown;
            }

            return new PlayerTransferData()
            {
                Level = _level,
                XP = _xp,
                CurrentHealth = Health.CurrentHealth,
                Coins = _coins,
                AbilityCooldowns = abilityCooldowns,
            };
        }

        public void LoadPlayerData(PlayerTransferData playerData)
        {
            HasPlayerData = false;

            for (int i = 0; i < _abilities.Length; i++)
            {
                _abilities[i].SetCooldown(playerData.AbilityCooldowns[i]);
            }

            Health.SetHealth(playerData.CurrentHealth);

            // Coins are not protected on the client by 'PluginAuthority', we can set it directly.
            _coins = playerData.Coins;

            // When the custom plugin is involved, Level and XP are handled exclusively by the plugin, we must send them via an RPC.
            RPC_LoadPlayerXP(playerData.Level, playerData.XP);
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            base.Spawned();

            name = Object.InputAuthority.ToString();

            _lastVisibleLevel = _level;

            // Player circle is visible only for the local player
            _playerCircle.SetActive(HasStateAuthority);

            if (HasStateAuthority)
            {
                if (ApplicationSettings.IsBatchMode && ApplicationSettings.HasPlayerNamePrefix)
                {
                    // During batch mode testing generate player name from prefix and random part.
                    _nickname = ApplicationSettings.PlayerNamePrefix + Object.StateAuthority;
                }
                else
                {
                    // Set player nickname that is saved in UIGameMenu
                    _nickname = PlayerPrefs.GetString("PlayerName");
                }

                // Do not show nameplate for local player
                _nameplate.gameObject.SetActive(false);

                Respawn(KCC.Position, KCC.LookRotation, ConnectionManager.Instance.TransferData == null);
            }
            else
            {
                // For proxy players turn off all virtual cameras to not override the ones from local player
                var cameras = _cameraHandle.GetComponentsInChildren<CinemachineCamera>();
                for (int i = 0; i < cameras.Length; i++)
                {
                    cameras[i].enabled = false;
                }
            }

            if (StateMachineController != null)
            {
                // State machines are updated manually for all enemies
                // to have more control when the update is done (after blackboard update, only when alive, etc.).
                StateMachineController.SetManualUpdate(true);
            }

            HasPlayerData = true;

            // In case the nickname is already changed,
            // we need to trigger the change manually
            OnNicknameChanged();
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork();

            if (KCC.Position.y < -15f || Health.IsFinished)
            {
                // Player fell or is killed, let's respawn
                var spawnData = Context.GameManager.GetSpawnData();
                Respawn(spawnData.Position, spawnData.Rotation);
                return;
            }

            KCC.SetActive(Health.IsAlive);

            if (Health.IsAlive == false)
                return;

            ProcessSensors();
            RunStateMachine();
            ProcessMovement(Desires);

            if (Desires.Interact && Desires.Interactable != null)
            {
                Desires.Interactable.Interact(this);
                Desires.Interactable = null;
            }

            if (KCC.IsGrounded)
            {
                // Stop jumping
                _isJumping = false;
            }

            Desires.Reset();
        }

        public override void Render()
        {
            base.Render();

            // Set basic animation parameters
            Animator.SetFloat(AnimatorId.Speed, KCC.RealSpeed, 0.2f, Time.deltaTime);
            Animator.SetBool(AnimatorId.Grounded, KCC.IsGrounded);

            StateMachineController.ManualRender();

            if (HasPlayerData)
            {
                // Play level up effect if player has levelled up
                if (_level > _lastVisibleLevel)
                {
                    _levelUpEffect.Play();
                    PlaySoundEffect(_levelUpSound, EForceBehaviour.ForceAny);
                }

                _lastVisibleLevel = _level;

            #if UNITY_EDITOR
                UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
                if (keyboard != null && keyboard.lKey.wasPressedThisFrame && HasStateAuthority)
                {
                    RPC_LevelUp();
                }
            #endif
            }
        }

        // IStateMachineOwner INTERFACE

        void IStateMachineOwner.CollectStateMachines(List<IStateMachine> stateMachines)
        {
            _stateMachine = new AgentBehaviourMachine("Player", this, GetComponentsInChildren<AgentStateBehaviour>());
            stateMachines.Add(_stateMachine);
        }

        // MONOBEHAVIOUR

        private void LateUpdate()
        {
            // Only local player needs to update the camera
            if (HasStateAuthority == false)
                return;

            if (Health.IsAlive == false)
                return;

            // Update camera

            float verticalLookProgress = MathUtility.Map(_playerInput.LookAngleLimit, new Vector2(0f, 1f), _playerInput.CurrentInput.LookRotation.x);

            var handlePosition = _cameraHandle.localPosition;
            float targetDistance = Mathf.Lerp(_cameraDistanceRange.x, _cameraDistanceRange.y, verticalLookProgress);
            handlePosition.z = Mathf.Lerp(handlePosition.z, targetDistance, Time.deltaTime * _cameraZoomChangeSpeed);
            _cameraHandle.localPosition = handlePosition;

            var cameraRotation = Quaternion.Euler(_playerInput.CurrentInput.LookRotation.x, _playerInput.CurrentInput.LookRotation.y, 0f);
            _cameraRotation = Quaternion.Lerp(_cameraRotation, cameraRotation, Time.deltaTime * _cameraRotationChangeSpeed);
            _cameraPosition = Vector3.Lerp(_cameraPosition, transform.position, Time.deltaTime * _cameraPositionChangeSpeed);

            var cameraPivot = _cameraHandle.parent;
            cameraPivot.rotation = _cameraRotation;
            cameraPivot.position = _cameraPosition;
        }

        // IInterestEnter INTERFACE

        void IInterestEnter.InterestEnter(PlayerRef player)
        {
            _lastVisibleLevel = _level;
        }

        // PRIVATE METHODS

        // Even on state authority, we cannot modify networked properties with 'PluginAuthority' directly and the RPC must go through the server plugin.
        // If the server plugin is not involved, this method is called immediately.
        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_LoadPlayerXP(int level, int xp)
        {
            _level = level;
            _xp    = xp;

            // Prevent showing level up effect after loading player data.
            _lastVisibleLevel = _level;

            HasPlayerData = true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_LevelUp()
        {
            ++_level;
        }

        private void RunStateMachine()
        {
            int abilityIndex = Input.CurrentInput.AbilityIndex;

            if (abilityIndex >= 0 && abilityIndex < _abilities.Length)
            {
                _stateMachine.TryActivateState(_abilities[abilityIndex]);
            }

            StateMachineController.ManualFixedUpdate();
        }

        private void Respawn(Vector3 position, Quaternion rotation, bool playEffects = true)
        {
            Health.Revive();
            KCC.SetPosition(position);
            KCC.SetLookRotation(rotation);

            Input.ResetLookRotation();
            Desires.Rotation = KCC.TransformRotation;

            _moveVelocity = Vector3.zero;

            // Play spawn effects
            if (playEffects)
            {
                _stateMachine.ForceActivateState<SpawnState>();
            }
        }

        private void ProcessMovement(PlayerDesires desires)
        {
            float jumpImpulse = 0f;

            if (desires.Jump)
            {
                // Set world space jump vector
                jumpImpulse = _jumpImpulse;
                _isJumping = true;
            }

            // It feels better when the player falls quicker
            KCC.SetGravity(KCC.RealVelocity.y >= 0f ? _upGravity : _downGravity);

            KCC.SetLookRotation(desires.Rotation.eulerAngles);

            bool isMoving = desires.MoveVelocity != Vector3.zero;
            _moveVelocity = Vector3.Lerp(_moveVelocity, desires.MoveVelocity, GetAcceleration(isMoving) * Runner.DeltaTime);

            KCC.Move(_moveVelocity, jumpImpulse);
        }

        private float GetAcceleration(bool isMoving)
        {
            if (isMoving)
                return KCC.IsGrounded ? _groundAcceleration : _airAcceleration;

            // We are stopping
            float deceleration = KCC.IsGrounded ? _groundDeceleration : _airDeceleration;

            // Deceleration is slower when ability started to prevent abrupt stops.
            // This creates slide to attack effect.
            return IsAbilityActive() ? deceleration * 0.3f : deceleration;
        }

        private bool IsAbilityActive()
        {
            for (int i = 0; i < _abilities.Length; i++)
            {
                if (_stateMachine.ActiveStateId == _abilities[i].StateId)
                    return true;
            }

            return false;
        }

        private void OnJumpingChanged()
        {
            if (_isJumping)
            {
                PlaySpeech(_jumpSpeech);
            }
            else
            {
                AudioSource.PlayClipAtPoint(_landAudioClip, KCC.Position, 1f);
            }
        }

        private void OnNicknameChanged()
        {
            _nameplate.SetName(Nickname);
        }
    }
}
