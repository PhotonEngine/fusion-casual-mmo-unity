using Fusion;
using Fusion.Addons.Drawing;
using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Network-synchronized state container for enemy AI behavior and targeting.
    /// Uses bit-packed flags for efficient network synchronization of boolean states.
    /// </summary>
    public struct Blackboard : INetworkStruct
    {
        public bool              AtDestination     { get { return _flags.IsBitSet(0); } set { _flags.SetBit(0, value); } }
        public bool              InAttackRange     { get { return _flags.IsBitSet(1); } set { _flags.SetBit(1, value); } }
        public bool              HasLineOfSight    { get { return _flags.IsBitSet(2); } set { _flags.SetBit(2, value); } }

        public Vector3Compressed SpawnPosition;
        public Vector3Compressed Destination;
        public float             Rotation;

        public NetworkId         Target;
        public float             Fear;

        private byte _flags;
    }

    /// <summary>
    /// Networked enemy agent with dynamic level scaling and NavMesh-based movement.
    /// Features:
    /// - Area-based level scaling with health adjustment
    /// - Network-synchronized movement and targeting
    /// - Manual state machine updates for precise control
    /// - Automatic authority management for distributed control
    /// </summary>
    public class Enemy : Agent, IStateAuthorityChanged
    {
        // PUBLIC MEMBERS

        [Networked]
        public ref Blackboard Blackboard      => ref MakeRef<Blackboard>();
        [Networked]
        public NetworkId      SpawnerId       { get; set; }
        [Networked]
        public int            BaseLevel       { get; set; }
        [Networked]
        public int            AreaLevel       { get; set; }

        public NavMeshAgent   NavMeshAgent    => _navMeshAgent;
        public int            KillXP          => _killXP;
        public override int   Level           => BaseLevel + AreaLevel;

        public bool           DebugLog        { get => _debugLog; set => _debugLog = value; }
        public bool           DebugDraw       { get => _debugDraw; set => _debugDraw = value; }

        // PRIVATE MEMBERS

        [SerializeField]
        private NavMeshAgent _navMeshAgent;
        [SerializeField]
        private float _attackRange = 1f;
        [SerializeField][PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _killXP = 10;

        [Header("DEBUG")]
        [SerializeField]
        private bool _debugLog = false;
        [SerializeField]
        private bool _debugDraw = false;

        private int _lastDespawnRequest;
        private Vector3 _lastNavMeshDestination;

        // PUBLIC METHODS

        /// <summary>
        /// Halts enemy movement and updates NavMesh state.
        /// Optionally preserves or clears rotation when stopping.
        /// </summary>
        public void StopMovement(bool clearRotation = false)
        {
            if (Blackboard.AtDestination == false)
            {
                PrintDebugMessage("Stop Movement");
            }

            // Clear destination
            Blackboard.Destination = KCC.Position;
            Blackboard.AtDestination = true;

            // Clear pathfinding
            NavMeshAgent.isStopped = true;
            NavMeshAgent.nextPosition = KCC.Position;
            NavMeshAgent.destination = KCC.Position;

            if (clearRotation)
            {
                Blackboard.Rotation = KCC.TransformRotation.eulerAngles.y;
            }
        }

        /// <summary>
        /// Updates enemy level based on area and scales health proportionally.
        /// Maintains current health percentage while adjusting max health for new level.
        /// </summary>
        public void AdjustAreaLevel(int areaLevel)
        {
            if (areaLevel == AreaLevel)
                return;

            float previousHealthProgress = Health.CurrentHealth / (float)Health.MaxHealth;

            AreaLevel = areaLevel;

            // Level influences enemy max health. Scaling health will keep
            // the same health progress while changing enemy level.
            Health.SetHealth(Mathf.CeilToInt(previousHealthProgress * Health.MaxHealth));

            PrintDebugMessage($"Level set to {Level}");
        }

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            base.Spawned();

            // Disable automatic NavMeshAgent updates to allow for network-synchronized movement
            NavMeshAgent.updatePosition = false;
            NavMeshAgent.updateRotation = false;
            NavMeshAgent.Warp(transform.position);

            if (HasStateAuthority)
            {
                StopMovement();
                Blackboard.SpawnPosition = transform.position;

                // Release authority right away.
                // Enemy control must always be claimed.
                Object.ReleaseStateAuthority();
            }

            if (StateMachineController != null)
            {
                // State machines are updated manually for all enemies
                // to have more control when the update is done (after blackboard update, only when alive, etc.).
                StateMachineController.SetManualUpdate(true);
            }
        }

        public override sealed void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork();

            KCC.SetActive(Health.IsAlive);

            if (Health.IsFinished)
            {
                TryDespawn();
                return;
            }

            if (Health.IsAlive == false)
                return;

            UpdateAreaLevel();
            ProcessSensors();

            var target = Runner.FindObject(Blackboard.Target);
            if (target != null)
            {
                Blackboard.InAttackRange = Vector3.SqrMagnitude(target.transform.position - KCC.Position) < _attackRange * _attackRange;
            }
            else
            {
                // Target not valid anymore
                Blackboard.Target = default;
                Blackboard.InAttackRange = false;
                Blackboard.HasLineOfSight = false;
            }

            OnEnemyUpdate();

            StateMachineController.ManualFixedUpdate();

            ValidatePathfinding();
            TryMove();
        }

        public override void Render()
        {
            base.Render();

            StateMachineController.ManualRender();

            Animator.SetFloat(AnimatorId.Speed, KCC.RealSpeed, 0.2f, Time.deltaTime);

            if (_debugDraw && (HasStateAuthority || NetworkRunner.Instances.Count < 2))
            {
                var playerObject = Runner.GetPlayerObject(Object.StateAuthority);
                if (playerObject != null)
                {
                    Draw.Line(transform.position + Vector3.up, playerObject.transform.position + Vector3.up, Color.magenta);
                }
            }
        }

        // MonoBehaviour INTERFACE

        private void OnDisable()
        {
            // Force reset enemy transform to defaults.
            // This is a FIX for broken Transform state when the object is immediately disabled after triggering Respawn animation.
            Animator.transform.localPosition = Vector3.zero;
            Animator.transform.localScale    = Vector3.one;
        }

        // IStateAuthorityChanged INTERFACE

        void IStateAuthorityChanged.StateAuthorityChanged()
        {
            if (HasStateAuthority)
            {
                // Snap NavMesh agent to current position
                NavMeshAgent.nextPosition = KCC.Position;
            }
            else
            {
                if (NavMeshAgent.isOnNavMesh)
                {
                    // Stop NavMeshAgent processing
                    NavMeshAgent.isStopped = true;
                }
            }
        }

        // PROTECTED METHODS

        protected virtual void OnEnemyUpdate() {}

        // PRIVATE METHODS

        /// <summary>
        /// Ensures NavMeshAgent and actual position/rotation stay synchronized.
        /// Handles edge cases like partial paths and invalid positions.
        /// </summary>
        private void ValidatePathfinding()
        {
            var dirToDestination = Blackboard.Destination - KCC.Position;
            dirToDestination.y = 0f; // Clear Y difference

            // Check if already at destination
            if (dirToDestination.sqrMagnitude < 0.1f)
            {
                StopMovement();
                return;
            }

            var dirToAgent = NavMeshAgent.nextPosition - KCC.Position;
            dirToAgent.y = 0f;

            // NavMeshAgent is too far from the enemy, snap it back to enemy position
            if (Vector3.SqrMagnitude(dirToAgent) > 1f)
            {
                // Snap NavMeshAgent a little bit ahead of the owner position to avoid glitches
                var offset = dirToAgent.normalized * 0.2f;
                NavMeshAgent.nextPosition = new Vector3(KCC.Position.x, NavMeshAgent.nextPosition.y, KCC.Position.z) + offset;
                return;
            }

            var destinationsDiff = Blackboard.Destination - NavMeshAgent.destination;
            destinationsDiff.y = 0f;

            if (Vector3.SqrMagnitude(destinationsDiff) > 0.1f)
            {
                if (NavMeshAgent.pathStatus == NavMeshPathStatus.PathPartial && _lastNavMeshDestination != NavMeshAgent.destination)
                {
                    PrintDebugMessage($"Path status {NavMeshAgent.pathStatus}, destination changed from {(Vector3)Blackboard.Destination} to {NavMeshAgent.destination}");

                    // Path is only partial, just accept it
                    Blackboard.Destination = NavMeshAgent.destination;

                    // Update last NavMesh destination so partial path is accepted only once
                    _lastNavMeshDestination = NavMeshAgent.destination;
                    return;
                }

                var destination = (Vector3)Blackboard.Destination;

                if (AIUtility.SnapToNavMesh(ref destination, 2f) == false)
                {
                    PrintDebugMessage($"Enemy {gameObject.name}: Target destination {destination} is too far from NavMesh", gameObject);
                    StopMovement();
                    return;
                }

                // Correct destination (needs to be on navmesh)
                Blackboard.Destination = destination;
                _lastNavMeshDestination = destination;

                // Try to snap enemy to NavMesh if not already
                if (NavMeshAgent.isOnNavMesh == false)
                {
                    PrintDebugMessage("Trying to snap enemy to NavMesh.");

                    var navMeshAgentPosition = NavMeshAgent.nextPosition;

                    if (AIUtility.SnapToNavMesh(ref navMeshAgentPosition, 2f) == false)
                    {
                        PrintDebugMessage($"NavMeshAgent position {navMeshAgentPosition} is too far from NavMesh", true);
                        StopMovement();
                        return;
                    }

                    KCC.SetPosition(navMeshAgentPosition);
                    NavMeshAgent.nextPosition = navMeshAgentPosition;
                }

                PrintDebugMessage($"Calculating new path. NavMeshAgent.nextPosition:{NavMeshAgent.nextPosition}, KCC.Position:{KCC.Position}, new destination on NavMesh {destination} (desired destination {(Vector3)Blackboard.Destination})");

                if (NavMeshAgent.SetDestination(Blackboard.Destination) == false)
                {
                    StopMovement();
                    return;
                }
            }

            Blackboard.AtDestination = false;
            NavMeshAgent.isStopped = false;

            if (NavMeshAgent.pathPending)
                return;

            if (NavMeshAgent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                Debug.LogError($"Enemy {gameObject.name}: Path not found. NavMeshAgent.nextPosition:{NavMeshAgent.nextPosition}, NavMeshAgent.destination:{NavMeshAgent.destination}, KCC.Position:{KCC.Position}, Blackboard.Destination:{(Vector3)Blackboard.Destination}.", gameObject);
                StopMovement();
            }
        }

        /// <summary>
        /// Smoothly moves the enemy towards NavMeshAgent's desired position.
        /// Handles rotation interpolation and speed clamping.
        /// </summary>
        private void TryMove()
        {
            var lookRotation = KCC.LookRotation;
            var dirToAgent = NavMeshAgent.nextPosition - KCC.Position;
            dirToAgent.y = 0f;

            var lookDirection = dirToAgent == Vector3.zero ? NavMeshAgent.desiredVelocity : dirToAgent;
            if (lookDirection != Vector3.zero)
            {
                lookRotation = Quaternion.LookRotation(lookDirection);
            }
            else if (Blackboard.AtDestination && Blackboard.Rotation != 0f)
            {
                // When at destination, look can be controlled by blackboard value
                lookRotation = Quaternion.Euler(0f, Blackboard.Rotation, 0f);
            }

            KCC.SetLookRotation(Quaternion.Lerp(KCC.LookRotation, lookRotation, Runner.DeltaTime * 8f));

            if (dirToAgent != Vector3.zero)
            {
                float distance = dirToAgent.magnitude;
                dirToAgent /= distance;

                // Clamp speed to NavMeshAgent.speed. Too large move velocity (in case of an error)
                // will resolve in a very bad performance.
                float speed = distance * Runner.TickRate;
                KCC.Move(Mathf.Min(speed, NavMeshAgent.speed) * dirToAgent);
            }
            else
            {
                // Call Move anyway so for example character can fall
                KCC.Move(Vector3.zero);
            }
        }

        /// <summary>
        /// Attempts to despawn through the original spawner for proper cleanup.
        /// Retries periodically if spawner is temporarily unavailable.
        /// </summary>
        private void TryDespawn()
        {
            if (SpawnerId.IsValid == false)
            {
                Runner.Despawn(Object);
                return;
            }

            // Try to request despawn every second
            if (_lastDespawnRequest + Runner.TickRate < Runner.Tick)
            {
                var spawnerObject = Runner.FindObject(SpawnerId);
                if (spawnerObject != null)
                {
                    var spawner = spawnerObject.GetComponent<EnemySpawner>();
                    if (spawner.RequestDespawn(Object.Id))
                    {
                        Runner.Despawn(Object);
                        return;
                    }
                }

                _lastDespawnRequest = Runner.Tick;
            }
        }

        /// <summary>
        /// Updates enemy level based on current area unless in combat.
        /// </summary>
        private void UpdateAreaLevel()
        {
            if (Area == null)
                return;

            if (Blackboard.InAttackRange)
                return; // Enemy that is in combat will not change level

            AdjustAreaLevel(Area.Level);
        }

        // DEBUG

        private void OnDrawGizmos()
        {
            if (Application.isPlaying == false)
                return;

            if (Object == null)
                return; // Enemy not spawned

            if (Blackboard.AtDestination == false)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(transform.position, Blackboard.Destination);
                Gizmos.DrawSphere(Blackboard.Destination, 0.5f);
            }

            if (NavMeshAgent.isOnNavMesh == true && NavMeshAgent.isStopped == false)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(transform.position, NavMeshAgent.nextPosition);
                Gizmos.DrawSphere(NavMeshAgent.nextPosition, 0.1f);
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void PrintDebugMessage(string message, bool warning = false)
        {
            if (_debugLog == false && warning == false)
                return;

            if (warning)
            {
                Debug.LogWarning($"Enemy {gameObject.name}: {message}", gameObject);
            }
            else
            {
                Debug.Log($"Enemy {gameObject.name}: {message}", gameObject);
            }
        }
    }
}
