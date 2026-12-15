using System.Collections.Generic;
using Fusion.Addons.SimpleKCC;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace FusionCasualMMO.PlayerAI
{
    /// <summary>
    /// Controls AI behavior for player characters, handling navigation, combat, area exploration,
    /// chest looting and ability usage (Dash + the ultimate fire AoE).
    /// Uses NavMesh for pathfinding and implements a simple state machine for different behaviors.
    /// PlayerAI is used for batch mode testing. Check online documentation for more info.
    /// </summary>
    [DefaultExecutionOrder(1)] // Needs to be executed after PlayerInput to override regular input
    public class PlayerAI : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField]
        private bool _runPlayerAI;
        [SerializeField, Tooltip("Areas the AI is allowed to explore (ordered by progression is not required)")]
        private int[] _wanderAreaIds = { 0, 1, 2, 3 };

        [Header("Combat")]
        [SerializeField, Tooltip("Distance within which the AI breaks off exploring to fight an enemy")]
        private float _engageRange = 12f;
        [SerializeField, Tooltip("How far to stay clear of our own fire AoE - the AI leaves the enemy burning in it, retreats at least this far, and only fights enemies beyond this radius")]
        private float _fireAvoidRadius = 6f;
        [SerializeField, Tooltip("Seconds to keep clear of the fire AoE after casting it")]
        private float _fireDuration = 4f;

        [Header("Abilities")]
        [SerializeField, Tooltip("Master switch for using Dash and the ultimate ability")]
        private bool _useAbilities = true;
        [SerializeField, Tooltip("Random delay range (seconds) between dashes while moving")]
        private Vector2 _dashInterval = new (4f, 9f);
        [SerializeField, Tooltip("Random delay range (seconds) between ultimate casts")]
        private Vector2 _ultimateInterval = new (10f, 18f);
        [SerializeField, Tooltip("Maximum distance to a target to cast the ultimate fire AoE")]
        private float _ultimateRange = 8f;

        [Header("Exploration")]
        [SerializeField, Range(0f, 1f), Tooltip("Chance to head to a nearby chest when choosing a new destination")]
        private float _chestVisitChance = 0.5f;
        [SerializeField, Tooltip("Search radius for chests to visit")]
        private float _chestSearchRadius = 40f;
        [SerializeField, Range(0f, 1f), Tooltip("Chance to head to a portal and explore the dungeon beyond it when choosing a new destination (only once the dungeon explore cooldown below has elapsed)")]
        private float _dungeonVisitChance = 0.25f;
        [SerializeField, Tooltip("Minimum distance for an exploration target so the AI travels instead of picking spots right next to it")]
        private float _minTargetDistance = 12f;
        [SerializeField, Tooltip("Min/max distance for the fallback wander target when no spawner is reachable")]
        private Vector2 _wanderRadius = new (15f, 30f);
        [SerializeField, Tooltip("Nearest areas always available to explore (so the AI always leaves the starting city)")]
        private int _baseUnlockedAreas = 3;
        [SerializeField, Tooltip("Player levels needed to unlock each additional, farther area to explore")]
        private int _levelsPerAreaUnlock = 3;
        [SerializeField, Tooltip("Seconds to explore a destination (e.g. a dungeon) before using a portal again, so the AI doesn't teleport straight back")]
        private float _dungeonExploreDuration = 75f;

        [Header("DEBUG")]
        [SerializeField]
        private bool _enableLogging;

        private Player _player;
        private SimpleKCC _kcc;

        private GameplayInput _input;

        private float StateTime => Time.timeSinceLevelLoad - _stateChangeTime;
        private EState _state;
        private float _stateChangeTime;

        private bool TargetIsValid => _currentTarget != null && _currentTarget.Object != null && _currentTarget.Health.IsAlive;
        private List<Enemy> _enemies = new(124);
        private Enemy _currentTarget;
        private float _targetUpdateCooldown;
        private float _enemyScanCooldown;

        private Vector3 _wanderTarget;
        private int _homeAreaId = -1;
        private readonly List<int> _areaByDistance = new(8);
        private readonly List<Vector3> _spawnerTargets = new(32);

        private Vector3 _firePosition;
        private float _fireTimer;

        private float _portalCooldown;
        private PortalState _portalState;

        private float _lookAroundCooldown;

        private bool HasPath => _pathUpdateCooldown > 0f && _path.corners.Length > 0;
        private float _pathUpdateCooldown;
        private int _currentPathCorner;
        private NavMeshPath _path;

        // Abilities
        private int _meleeButton = 1;
        private int _dashButton = 2;
        private int _ultimateButton = 3;
        private DashAbility _dashAbility;
        private SpawnEffectAbility _ultimateAbility;
        private float _dashCooldown;
        private float _ultimateCooldown;

        // One-shot ability button is held for a short window so the fixed-tick
        // simulation reliably samples it (the AI runs at render rate).
        private int _abilityHoldButton;
        private float _abilityHoldTime;

        // Chests
        private List<Chest> _chests = new(32);
        private Chest _chestTarget;

        // Portals (dungeon entrances)
        private List<RemotePortal> _portals = new(16);
        private RemotePortal _portalTarget;

        // MONOBEHAVIOUR

        private void Awake()
        {
            _player = GetComponent<Player>();
            _kcc = _player.KCC;
            _path = new NavMeshPath();
            _runPlayerAI |= ApplicationSettings.RunPlayerAI;

            // Explore for a while before using any portal. Also seeds the cooldown for a freshly
            // transferred player (RemotePortal respawns the player as a new instance), so it won't
            // immediately teleport back out of a dungeon.
            _portalCooldown = _dungeonExploreDuration;

            CacheAbilities();
        }

        private void Update()
        {
            // In the Editor it is possible to toggle player AI on and off
            if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
            {
                // Toggle player AI
                _runPlayerAI = !_runPlayerAI;
            }

            if (_runPlayerAI == false)
            {
                // Re-pick an exploration target when the AI is toggled back on.
                _wanderTarget = Vector3.zero;
                return;
            }

            if (_player.HasStateAuthority == false)
                return;

            if (_player.Runner == null || _player.Runner.Exists(_player.Object) == false)
                return; // Player object is not valid

            if (_state == EState.None)
            {
                SetState(EState.Explore);
            }

            _pathUpdateCooldown   -= Time.deltaTime;
            _targetUpdateCooldown -= Time.deltaTime;
            _enemyScanCooldown    -= Time.deltaTime;
            _dashCooldown         -= Time.deltaTime;
            _ultimateCooldown     -= Time.deltaTime;
            _portalCooldown       -= Time.deltaTime;

            // One-shot inputs are recomputed every frame.
            _input.AbilityButton = 0;
            _input.Interact = false;

            switch (_state)
            {
                case EState.LookAround:  LookAround();  break;
                case EState.Explore:     Explore();     break;
                case EState.VisitChest:  VisitChest();  break;
                case EState.VisitPortal: VisitPortal(); break;
                case EState.AttackEnemy: AttackEnemy(); break;
            }

            // Stay clear of our own fire AoE so it doesn't damage us.
            AvoidFire();

            // While teleporting, keep the portal cooldown topped up so after arriving (e.g. in a
            // dungeon) the AI explores instead of immediately teleporting back.
            if (IsTeleporting())
                _portalCooldown = _dungeonExploreDuration;

            // Interact with chests / pickups in range. Portals are gated so the AI explores the
            // destination before using one again and won't bail out of a nearby fight.
            var interactable = _player.Desires.Interactable;
            if (interactable is Portal)
            {
                // RemotePortals do a cross-session transfer that isn't supported in batch mode (the
                // runner is owned by BatchModeManager, not ConnectionManager), so using one would
                // strand the bot in the teleport state - leave remote portals alone in batch mode.
                bool skipRemotePortal = interactable is RemotePortal && ApplicationSettings.IsBatchMode;

                if (skipRemotePortal == false && _portalCooldown <= 0f && EnemyWithinEngageRange() == false)
                    _input.Interact = true;
            }
            else if (interactable != null)
            {
                _input.Interact = true;
            }

            // Occasionally dash while moving to traverse the map faster.
            TryUseDash();

            // Keep a requested one-shot ability button pressed briefly so the
            // fixed-tick simulation reliably samples it (AI runs at render rate).
            if (_abilityHoldTime > 0f)
            {
                _abilityHoldTime -= Time.deltaTime;
                _input.AbilityButton = _abilityHoldButton;
            }

            // Override standard player input
            _player.Input.OverrideInput(_input);
        }

        // PRIVATE METHODS

        private void LookAround()
        {
            // Stop
            _input.RawMoveDirection = Vector2.zero;

            _lookAroundCooldown -= Time.deltaTime;

            if (_lookAroundCooldown > 0f)
                return;

            // Prioritise fighting if an enemy is around.
            if (GetClosestEnemy() != null)
            {
                SetState(EState.AttackEnemy);
                return;
            }

            // Now and then head off to a portal and explore the dungeon beyond it. Gated by the
            // portal cooldown so the AI explores its surroundings before delving again. Skipped in
            // batch mode, where the cross-session transfer behind a remote portal isn't supported.
            if (ApplicationSettings.IsBatchMode == false && _portalCooldown <= 0f && Random.value < _dungeonVisitChance)
            {
                _portalTarget = FindNearestPortal();
                if (_portalTarget != null)
                {
                    SetState(EState.VisitPortal);
                    return;
                }
            }

            // Sometimes go and loot a nearby chest.
            if (Random.value < _chestVisitChance)
            {
                _chestTarget = FindNearestChest();
                if (_chestTarget != null)
                {
                    SetState(EState.VisitChest);
                    return;
                }
            }

            SetState(EState.Explore);
        }

        /// <summary>
        /// Travels to a far exploration target (an enemy spawner out in the combat zones), fighting
        /// and looting along the way. This takes the AI out of the safe city instead of shuffling around it.
        /// </summary>
        private void Explore()
        {
            // Fight enemies that come close while travelling.
            if (TryEngageNearbyEnemy())
                return;

            if (HasPath == false)
            {
                if (_wanderTarget == Vector3.zero)
                {
                    _wanderTarget = GetExplorationTarget();

                    if (_wanderTarget == Vector3.zero)
                    {
                        // Nothing to head to right now - pause briefly then retry.
                        SetState(EState.LookAround);
                        return;
                    }
                }

                if (CalculatePath(_wanderTarget, 8f) == false)
                {
                    // Target unreachable - pick a different one next time.
                    _wanderTarget = Vector3.zero;
                    return;
                }
            }

            Move();

            // Arrived near the destination - look around (fight / loot / pick a new target).
            // Generous radius so a target snapped onto the NavMesh still counts as reached.
            if (Vector3.SqrMagnitude(_wanderTarget - _kcc.Position) < 25f)
            {
                _wanderTarget = Vector3.zero;
                SetState(EState.LookAround);
            }
        }

        private void VisitChest()
        {
            // Fight enemies that come close on the way to the chest.
            if (TryEngageNearbyEnemy())
                return;

            // Abort if the chest is gone or already opened (it is opened by the interaction handler below).
            if (_chestTarget == null || _chestTarget.Object == null || _chestTarget.IsOpen)
            {
                SetState(EState.LookAround);
                return;
            }

            // Give up if it takes too long (e.g. the chest is unreachable).
            if (StateTime > 20f)
            {
                SetState(EState.Explore);
                return;
            }

            if (HasPath == false)
            {
                if (CalculatePath(_chestTarget.transform.position, 5f) == false)
                {
                    SetState(EState.Explore);
                    return;
                }
            }

            Move();
        }

        /// <summary>
        /// Travels to a portal to explore the dungeon (or scene) on the other side. The teleport itself
        /// is triggered by the shared interaction handling in Update once the portal is in range.
        /// </summary>
        private void VisitPortal()
        {
            // Fight enemies that come close on the way to the portal.
            if (TryEngageNearbyEnemy())
                return;

            // Abort if the portal is gone, or the cooldown returned because a teleport just started -
            // from here the transfer is driven by the portal interaction in Update.
            if (_portalTarget == null || _portalTarget.Object == null || _portalCooldown > 0f)
            {
                SetState(EState.LookAround);
                return;
            }

            // Give up if it takes too long (e.g. the portal is unreachable).
            if (StateTime > 30f)
            {
                SetState(EState.Explore);
                return;
            }

            if (HasPath == false)
            {
                if (CalculatePath(_portalTarget.transform.position, 5f) == false)
                {
                    SetState(EState.Explore);
                    return;
                }
            }

            Move();
        }

        private void AttackEnemy()
        {
            // Finish placing the ultimate fire AoE if a cast is already in progress.
            if (IsCastingUltimate())
            {
                UpdateUltimateCast();
                return;
            }

            // Acquire / refresh the target. While our fire burns, prefer enemies that aren't
            // standing in it so we keep fighting other targets instead of waiting.
            if (TargetIsValid == false || _targetUpdateCooldown < 0f
                || (_fireTimer > 0f && IsInFire(_currentTarget.KCC.Position)))
            {
                _currentTarget = GetClosestEnemy(avoidFire: true);
                _targetUpdateCooldown = 2f;
            }

            if (TargetIsValid == false)
            {
                // No safe target. If the only living enemies are trapped in our fire, hold and
                // wait for it to clear, then re-engage. Otherwise go explore.
                if (_fireTimer > 0f && GetClosestEnemy() != null)
                {
                    _input.RawMoveDirection = Vector2.zero;
                    return;
                }

                SetState(EState.Explore);
                return;
            }

            // Stand still and aim while waiting for the ultimate to activate.
            if (_abilityHoldTime > 0f && _abilityHoldButton == _ultimateButton)
            {
                _input.RawMoveDirection = Vector2.zero;
                FaceTarget();
                return;
            }

            if (HasPath == false)
            {
                if (_enableLogging)
                {
                    Debug.Log($"PlayerAI (AttackEnemy): Calculating path to enemy {_currentTarget}", _currentTarget.gameObject);
                }

                if (CalculatePath(_currentTarget.KCC.Position, 1f) == false)
                {
                    // Enemy is not reachable, let's just explore for a bit
                    SetState(EState.Explore);
                    return;
                }
            }

            Move();

            float distanceToTarget = Vector3.Distance(_kcc.Position, _currentTarget.KCC.Position);

            // From time to time drop the ultimate fire AoE under the target.
            if (_useAbilities && _ultimateAbility != null && _ultimateCooldown <= 0f
                && _ultimateAbility.Cooldown <= 0f && distanceToTarget < _ultimateRange)
            {
                PressAbility(_ultimateButton);
                _ultimateCooldown = Random.Range(_ultimateInterval.x, _ultimateInterval.y);
                return;
            }

            // Melee attack when close to the enemy.
            if (distanceToTarget < 2f)
            {
                _input.AbilityButton = _meleeButton;
            }
        }

        /// <summary>
        /// Generates input to move along the calculated path.
        /// </summary>
        private void Move()
        {
            if (_path.corners.Length < 2)
            {
                // Stop
                _input.RawMoveDirection = Vector2.zero;
                return;
            }

            Vector3? currentCorner = _path.corners.Length > _currentPathCorner ? _path.corners[_currentPathCorner] : null;
            Vector3? nextCorner = _path.corners.Length > _currentPathCorner + 1 ? _path.corners[_currentPathCorner + 1] : null;

            Vector3 lookDirection = Vector3.zero;
            if (nextCorner.HasValue)
            {
                lookDirection = nextCorner.Value - _kcc.Position;
                lookDirection.y = 0f; // Clear Y difference between KCC position and NavMesh corners

                if (lookDirection.magnitude < 1f)
                {
                    _currentPathCorner++;
                }
                else
                {
                    _input.RawMoveDirection = Vector2.up;
                }
            }
            else if (currentCorner.HasValue)
            {
                lookDirection = currentCorner.Value - _kcc.Position;
                lookDirection.y = 0f; // Clear Y difference between KCC position and NavMesh corners
                _input.RawMoveDirection = lookDirection.magnitude > 1f ? Vector2.up : Vector2.zero;
            }
            else
            {
                Debug.LogError("PlayerAI (Move): Something went terribly wrong", gameObject);
            }

            if (lookDirection.magnitude > 1f)
            {
                // Aim the move direction straight at the target corner. Movement is expressed
                // relative to LookRotation.y (see GameplayInput.GetMoveDirection), so smoothing
                // the yaw here makes the player move forward in a stale direction and orbit the
                // waypoint instead of reaching it. The visual turn is smoothed downstream in
                // LocomotionState, the same way enemies handle it in Enemy.TryMove.
                FaceDirection(lookDirection);
            }
        }

        /// <summary>
        /// Periodically dashes in the current movement direction while travelling.
        /// </summary>
        private void TryUseDash()
        {
            if (_useAbilities == false || _dashAbility == null)
                return;
            if (_abilityHoldTime > 0f)
                return; // another ability is already being triggered
            if (_input.AbilityButton != 0)
                return; // an ability (e.g. melee) is already requested this frame
            if (_input.RawMoveDirection == Vector2.zero)
                return; // only dash while moving
            if (_dashCooldown > 0f || _dashAbility.Cooldown > 0f)
                return;

            PressAbility(_dashButton);
            _dashCooldown = Random.Range(_dashInterval.x, _dashInterval.y);
        }

        /// <summary>
        /// True while the player is in the ultimate's targeting/placement state.
        /// </summary>
        private bool IsCastingUltimate()
        {
            return _useAbilities && _ultimateAbility != null && _player.StateMachine != null
                && _player.StateMachine.ActiveStateId == _ultimateAbility.StateId;
        }

        /// <summary>
        /// Drives the ultimate placement - drops the fire AoE under the current target.
        /// </summary>
        private void UpdateUltimateCast()
        {
            // Stop re-pressing the activation button and stand still while casting.
            _abilityHoldTime = 0f;
            _input.RawMoveDirection = Vector2.zero;

            // Place the AoE under the target, or just ahead of the player if the target was lost.
            var target = TargetIsValid ? _currentTarget.KCC.Position : _kcc.Position + _kcc.TransformDirection * 3f;
            _ultimateAbility.RequestAutoPlace(target);

            // Remember where the fire lands so we keep clear of it afterwards.
            _firePosition = target;
            _fireTimer = _fireDuration;
        }

        /// <summary>
        /// Switches to combat if a valid enemy is within engage range. Throttled to avoid scanning every frame.
        /// </summary>
        private bool TryEngageNearbyEnemy()
        {
            if (_enemyScanCooldown > 0f)
                return false;

            _enemyScanCooldown = 0.5f;

            var enemy = GetClosestEnemy();
            if (enemy != null && Vector3.SqrMagnitude(enemy.KCC.Position - _kcc.Position) < _engageRange * _engageRange)
            {
                _currentTarget = enemy;
                SetState(EState.AttackEnemy);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Finds the closest unopened chest within the search radius.
        /// </summary>
        private Chest FindNearestChest()
        {
            _chests.Clear();
            _player.Runner.GetAllBehaviours(_chests);

            Chest bestChest = null;
            float bestSqrDistance = _chestSearchRadius * _chestSearchRadius;

            for (int i = 0; i < _chests.Count; i++)
            {
                var chest = _chests[i];

                if (chest == null || chest.Object == null || chest.IsOpen)
                    continue;

                float sqrDistance = Vector3.SqrMagnitude(chest.transform.position - _kcc.Position);
                if (sqrDistance < bestSqrDistance)
                {
                    bestChest = chest;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestChest;
        }

        /// <summary>
        /// Finds the closest usable portal (a dungeon entrance / scene transition).
        /// </summary>
        private RemotePortal FindNearestPortal()
        {
            _portals.Clear();
            _player.Runner.GetAllBehaviours(_portals);

            RemotePortal bestPortal = null;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < _portals.Count; i++)
            {
                var portal = _portals[i];

                if (portal == null || portal.Object == null || portal.TargetSceneName.HasValue() == false)
                    continue;

                float sqrDistance = Vector3.SqrMagnitude(portal.transform.position - _kcc.Position);
                if (sqrDistance < bestSqrDistance)
                {
                    bestPortal = portal;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestPortal;
        }

        /// <summary>
        /// Picks a far exploration target. Prefers enemy spawners (out in the combat zones, never in the
        /// safe city) drawn from the nearest areas - the number of which grows with player level, so a
        /// fresh level 1 player stays near the start and won't run off to distant zones like the Wasteland.
        /// Returns zero when nothing worthwhile is found.
        /// </summary>
        private Vector3 GetExplorationTarget()
        {
            // Remember the starting area; exploration expands outwards from here.
            if (_homeAreaId < 0 && _player.AreaId >= 0)
                _homeAreaId = _player.AreaId;

            var areaManager = _player.Context.AreaManager;
            int homeAreaId = _homeAreaId >= 0 ? _homeAreaId : _player.AreaId;
            var homeArea = areaManager.GetArea(homeAreaId);

            // Order the wander areas by distance from home.
            _areaByDistance.Clear();
            _areaByDistance.AddRange(_wanderAreaIds);

            if (homeArea != null)
            {
                var homePosition = homeArea.transform.position;
                _areaByDistance.Sort((a, b) =>
                {
                    var areaA = areaManager.GetArea(a);
                    var areaB = areaManager.GetArea(b);
                    float sqrA = areaA != null ? (areaA.transform.position - homePosition).sqrMagnitude : float.MaxValue;
                    float sqrB = areaB != null ? (areaB.transform.position - homePosition).sqrMagnitude : float.MaxValue;
                    return sqrA.CompareTo(sqrB);
                });
            }

            // Nearest areas are always available; farther ones unlock as the player levels up.
            int unlocked = Mathf.Clamp(_baseUnlockedAreas + _player.Level / Mathf.Max(1, _levelsPerAreaUnlock), _baseUnlockedAreas, _areaByDistance.Count);

            float minSqr = _minTargetDistance * _minTargetDistance;

            // Collect enemy spawners from the unlocked areas that are far enough to travel to.
            _spawnerTargets.Clear();
            for (int i = 0; i < unlocked; i++)
            {
                var area = areaManager.GetArea(_areaByDistance[i]);
                if (area == null)
                    continue;

                var spawners = area.EnemySpawners;
                for (int s = 0; s < spawners.Length; s++)
                {
                    var position = spawners[s].transform.position;
                    if (Vector3.SqrMagnitude(position - _kcc.Position) > minSqr)
                        _spawnerTargets.Add(position);
                }
            }

            if (_spawnerTargets.Count > 0)
                return _spawnerTargets[Random.Range(0, _spawnerTargets.Count)];

            // No spawner worth travelling to (e.g. standing in the safe city) - head to the nearest
            // unlocked area centre that is far enough, so we still leave town.
            for (int i = 0; i < unlocked; i++)
            {
                var area = areaManager.GetArea(_areaByDistance[i]);
                if (area == null)
                    continue;

                var position = area.transform.position;
                if (Vector3.SqrMagnitude(position - _kcc.Position) > minSqr)
                    return position;
            }

            // Final fallback: a far random line-of-sight position.
            var losTarget = AIUtility.RandomLineOfSightPosition(transform.position, _wanderRadius.x, _wanderRadius.y);
            AIUtility.SnapToNavMesh(ref losTarget, 3f);
            if (Vector3.SqrMagnitude(losTarget - _kcc.Position) > minSqr)
                return losTarget;

            return Vector3.zero;
        }

        /// <summary>
        /// Keeps the player clear of its own ultimate fire AoE, which also damages the caster.
        /// </summary>
        private void AvoidFire()
        {
            if (_fireTimer <= 0f)
                return;

            // Don't move during the cast itself.
            if (IsCastingUltimate())
                return;

            _fireTimer -= Time.deltaTime;

            var fromFire = _kcc.Position - _firePosition;
            fromFire.y = 0f;

            // Only intervene if we're actually standing in the fire - step straight out of it and
            // don't attack while escaping. Otherwise let normal combat run so the AI can keep
            // fighting other nearby enemies (it just won't target the one standing in the fire).
            if (fromFire.magnitude < _fireAvoidRadius)
            {
                if (fromFire.sqrMagnitude > 0.01f)
                    FaceDirection(fromFire);

                _input.RawMoveDirection = Vector2.up;
                _input.AbilityButton = 0;
            }
        }

        /// <summary>
        /// True if a position is inside our active fire AoE. Enemies just outside the flames are fair game;
        /// only the one standing in the fire is off-limits (meleeing it would put us in the fire).
        /// </summary>
        private bool IsInFire(Vector3 position)
        {
            if (_fireTimer <= 0f)
                return false;

            var delta = position - _firePosition;
            delta.y = 0f;

            return delta.sqrMagnitude < _fireAvoidRadius * _fireAvoidRadius;
        }

        /// <summary>
        /// True while the player is teleporting through a portal.
        /// </summary>
        private bool IsTeleporting()
        {
            if (_player.StateMachine == null)
                return false;

            if (_portalState == null)
                _portalState = _player.StateMachine.GetState<PortalState>();

            return _portalState != null && _player.StateMachine.ActiveStateId == _portalState.StateId;
        }

        /// <summary>
        /// True if a valid enemy is within engage range.
        /// </summary>
        private bool EnemyWithinEngageRange()
        {
            var enemy = GetClosestEnemy();
            return enemy != null && Vector3.SqrMagnitude(enemy.KCC.Position - _kcc.Position) < _engageRange * _engageRange;
        }

        /// <summary>
        /// Finds the closest valid enemy in the current area, with preference for current target
        /// </summary>
        private Enemy GetClosestEnemy(bool avoidFire = false)
        {
            _enemies.Clear();
            _player.Runner.GetAllBehaviours(_enemies);

            Enemy bestEnemy = null;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];

                if (enemy.Health.IsAlive == false)
                    continue;
                if (enemy.AreaId != _player.AreaId)
                    continue;
                if (avoidFire && IsInFire(enemy.KCC.Position))
                    continue; // don't fight an enemy standing in our own fire

                float sqrDistance = (enemy.KCC.Position - _kcc.Position).sqrMagnitude;

                if (enemy == _currentTarget)
                {
                    // Current enemy is preferred to prevent rapid target changes.
                    sqrDistance -= 4f;
                }

                if (sqrDistance < bestSqrDistance)
                {
                    bestEnemy = enemy;
                    bestSqrDistance = sqrDistance;
                }
            }

            return bestEnemy;
        }

        /// <summary>
        /// Faces the current target (used while casting in place).
        /// </summary>
        private void FaceTarget()
        {
            if (TargetIsValid == false)
                return;

            var direction = _currentTarget.KCC.Position - _kcc.Position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.01f)
            {
                FaceDirection(direction);
            }
        }

        /// <summary>
        /// Points the movement/look input towards a flat world direction.
        /// </summary>
        private void FaceDirection(Vector3 direction)
        {
            var lookAngleLimit = _player.Input.LookAngleLimit;
            float yaw = Quaternion.LookRotation(direction).eulerAngles.y;
            _input.LookRotation = new Vector2((lookAngleLimit.x + lookAngleLimit.y) * 0.5f, yaw);
        }

        /// <summary>
        /// Requests a one-shot ability press, held briefly so the simulation samples it.
        /// </summary>
        private void PressAbility(int button)
        {
            _abilityHoldButton = button;
            _abilityHoldTime = 0.2f;
        }

        /// <summary>
        /// Calculates a NavMesh path to the destination, ensuring both start and end points are valid
        /// </summary>
        private bool CalculatePath(Vector3 destination, float pathUpdateCooldown)
        {
            StopMovement();

            // Snap destination to NavMesh
            if (AIUtility.SnapToNavMesh(ref destination, 10f) == false)
            {
                Debug.LogError($"PlayerAI: Destination {destination} is not close to the NavMesh.");
                return false;
            }

            var startPosition = _kcc.Position;

            // Snap player position to NavMesh
            if (AIUtility.SnapToNavMesh(ref startPosition, 10f) == false)
            {
                Debug.LogError($"PlayerAI: Player position {startPosition} is not close to the NavMesh.");
                return false;
            }

            if (NavMesh.CalculatePath(startPosition, destination, NavMesh.AllAreas, _path) == false)
                return false;

            if (_path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogWarning($"PlayerAI: Path is only partial (from:{startPosition} to:{destination}", gameObject);
                return false;
            }

            _pathUpdateCooldown = pathUpdateCooldown;
            return true;
        }

        private void StopMovement()
        {
            // Invalidate path
            _path.ClearCorners();
            _pathUpdateCooldown = 0f;
            _currentPathCorner = 0;
        }

        /// <summary>
        /// Caches ability references and their input buttons by type, so the behaviour does
        /// not depend on the order of the abilities array on the prefab.
        /// </summary>
        private void CacheAbilities()
        {
            var abilities = _player.Abilities;
            if (abilities == null)
                return;

            for (int i = 0; i < abilities.Length; i++)
            {
                switch (abilities[i])
                {
                    case MeleeAbility:
                        _meleeButton = i + 1;
                        break;
                    case DashAbility dash:
                        _dashAbility = dash;
                        _dashButton = i + 1;
                        break;
                    case SpawnEffectAbility ultimate:
                        _ultimateAbility = ultimate;
                        _ultimateButton = i + 1;
                        break;
                }
            }
        }

        /// <summary>
        /// Changes the AI state and resets relevant variables
        /// </summary>
        private void SetState(EState state)
        {
            if (state == _state)
                return;

            if (_enableLogging)
            {
                Debug.Log($"PlayerAI ({_player.Runner.LocalPlayer}): Changed state to {state}", _player.gameObject);
            }

            _state = state;
            _stateChangeTime = Time.timeSinceLevelLoad;

            StopMovement();

            // Pick a fresh exploration target on the next Explore tick.
            _wanderTarget = Vector3.zero;
            _input.AbilityButton = 0;

            if (state == EState.LookAround)
            {
                _lookAroundCooldown = Random.Range(2f, 10f);
            }
        }

        // DATA STRUCTURES

        /// <summary>
        /// Represents the different states the AI can be in
        /// </summary>
        private enum EState
        {
            None,
            LookAround,
            Explore,
            VisitChest,
            VisitPortal,
            AttackEnemy,
        }
    }
}
