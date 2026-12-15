using Fusion;
using UnityEditor;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// A custom Unity Editor window to inspect and debug enemies and enemy spawners in the game.
    /// Provides detailed information about the selected enemy or spawner, such as stats, state machine, and navigation data.
    /// </summary>
    public class EnemyInspector : EditorWindow
    {
        [MenuItem("Tools/Fusion Casual MMO/Enemy Inspector")]
        public static void ShowWindow()
        {
            GetWindow<EnemyInspector>("Enemy Inspector");
        }

        private void OnGUI()
        {
            if (Application.isPlaying == false)
            {
                EditorGUILayout.LabelField("Enter Play Mode first.");
                return;
            }

            // Get the first selected object in the scene
            if (Selection.activeGameObject != null)
            {
                var selectedObject = Selection.activeGameObject;
                var enemy = selectedObject.GetComponentInParent<Enemy>();
                var enemySpawner = selectedObject.GetComponentInParent<EnemySpawner>();

                if (enemy != null)
                {
                    EnemyGUI(enemy);
                }
                else if (enemySpawner != null)
                {
                    EnemySpawnerGUI(enemySpawner);
                }
                else
                {
                    EditorGUILayout.LabelField("Selected object does not have an Enemy or EnemySpawner script attached.");
                }
            }
            else
            {
                EditorGUILayout.LabelField("No enemy object selected.");
            }
        }

        private void EnemyGUI(Enemy enemy)
        {
            if (enemy.Object == null)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Selected Object: {enemy.name}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"State Authority: {enemy.Object.StateAuthority}");
            EditorGUILayout.LabelField($"Has State Authority: {enemy.HasStateAuthority}");

            var sendPriorityByDistance = enemy.GetComponent<SendPriorityByDistance>();
            if (sendPriorityByDistance != null)
            {
                EditorGUILayout.LabelField($"Priority: {sendPriorityByDistance.CurrentPriority}");
            }

            EditorGUILayout.LabelField($"Spawner Id: {enemy.SpawnerId}");
            EditorGUILayout.LabelField($"Area Id: {enemy.AreaId}");
            EditorGUILayout.Space();

            if (GUILayout.Button(enemy.DebugLog ? "Disable Debug" : "Enable Debug", GUILayout.MaxWidth(170f)))
            {
                enemy.DebugLog = !enemy.DebugLog;
                enemy.DebugDraw = enemy.DebugLog;
                EditorUtility.SetDirty(enemy);
            }
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Basic Stats", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Level: {enemy.Level}");
            EditorGUILayout.LabelField($"Base Level: {enemy.BaseLevel}");
            EditorGUILayout.LabelField($"Health: {enemy.Health.CurrentHealth}");
            EditorGUILayout.LabelField($"Max Health: {enemy.Health.MaxHealth}");
            EditorGUILayout.LabelField($"Position: {enemy.KCC.Position}");
            EditorGUILayout.LabelField($"Speed: {enemy.KCC.RealSpeed}");
            EditorGUILayout.Space();

            var previousState =  enemy.StateMachineController.StateMachines[0].PreviousState;
            var previousStateName = previousState != null ? previousState.Name : "None";

            EditorGUILayout.LabelField("AI Control", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Active State: {enemy.StateMachineController.StateMachines[0].ActiveState.Name}");
            EditorGUILayout.LabelField($"Previous State: {previousStateName}");
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Blackboard", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Spawn Position: {(Vector3)enemy.Blackboard.SpawnPosition}");
            EditorGUILayout.LabelField($"Destination: {(Vector3)enemy.Blackboard.Destination}");
            EditorGUILayout.LabelField($"AtDestination: {enemy.Blackboard.AtDestination}");
            EditorGUILayout.LabelField($"Target: {enemy.Blackboard.Target}");
            EditorGUILayout.LabelField($"Distance to Target: {GetDistanceToTarget(enemy)}");
            EditorGUILayout.LabelField($"InAttackRange: {enemy.Blackboard.InAttackRange}");
            EditorGUILayout.LabelField($"HasLineOfSight: {enemy.Blackboard.HasLineOfSight}");
            EditorGUILayout.LabelField($"Fear: {enemy.Blackboard.Fear}");
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("NavMeshAgent", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Speed: {enemy.NavMeshAgent.velocity.magnitude}");
            EditorGUILayout.LabelField($"MaxSpeed: {enemy.NavMeshAgent.speed}");
            EditorGUILayout.LabelField($"IsOnNavMesh: {enemy.NavMeshAgent.isOnNavMesh}");
            EditorGUILayout.LabelField($"IsStopped: {(enemy.NavMeshAgent.isOnNavMesh ? enemy.NavMeshAgent.isStopped : "- (not on NavMesh)")}");
            EditorGUILayout.LabelField($"HasPath: {enemy.NavMeshAgent.hasPath}");
            EditorGUILayout.LabelField($"IsPathStale: {enemy.NavMeshAgent.isPathStale}");
            EditorGUILayout.LabelField($"Destination: {enemy.NavMeshAgent.destination}");
            EditorGUILayout.LabelField($"NextPosition: {enemy.NavMeshAgent.nextPosition}");
            EditorGUILayout.Space();

            int interpolationDelay = GetObjectInterpolationDelay(enemy);

            EditorGUILayout.LabelField("Interpolation", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Last Received Tick: {enemy.Object.LastReceiveTick.Raw}");
            EditorGUILayout.LabelField($"Interpolation Window : {GetInterpolationWindow(enemy)} ms");
            EditorGUILayout.LabelField(interpolationDelay >= 0 ? $"Interpolation Delay: {interpolationDelay} ms" : "Interpolation Delay: -");
            EditorGUILayout.LabelField($"RemoteTime Delay: {GetRemoteTimeDelay(enemy.Runner)} ms");
            EditorGUILayout.Space();
        }

        private void EnemySpawnerGUI(EnemySpawner spawner)
        {
            if (spawner.Object == null)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Selected Object: {spawner.name}");
            EditorGUILayout.LabelField($"State Authority: {spawner.Object.StateAuthority}");
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Basic Stats", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Enemy Count: {spawner.SpawnedEnemies.Count}");
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Enemies:", EditorStyles.boldLabel);
            for (int i = 0; i < spawner.SpawnedEnemies.Count; i++)
            {
                var enemyId = spawner.SpawnedEnemies[i];
                var enemyObject = spawner.Runner.FindObject(enemyId);
                var enemyStateAuthority = enemyObject != null ? enemyObject.StateAuthority.ToString() : "Unknown";

                EditorGUILayout.LabelField($"Enemy Id {enemyId}, Object {enemyObject}, Authority {enemyStateAuthority}");
            }
            EditorGUILayout.Space();
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }

        private int GetInterpolationWindow(Enemy enemy)
        {
            if (enemy.TryGetSnapshotsBuffers(out var from, out var to, out _) == false)
                return -1;

            return Mathf.RoundToInt((to.Tick - from.Tick) * enemy.Runner.DeltaTime * 1000f);
        }

        private int GetRemoteTimeDelay(NetworkRunner runner)
        {
            float currentTime = (runner.Tick + runner.LocalAlpha) * runner.DeltaTime;
            return Mathf.RoundToInt((currentTime - runner.RemoteRenderTime) * 1000f);
        }

        private int GetObjectInterpolationDelay(Enemy enemy)
        {
            if (enemy.TryGetSnapshotsBuffers(out var from, out var to, out float alpha) == false)
                return -1;

            // if (to.Tick == enemy.Object.LastReceiveTick && to.Tick < enemy.Runner.Tick)
            // 	return -1;

            float interpolationTick = Mathf.Lerp(from.Tick, to.Tick, alpha);
            float currentTick = enemy.Runner.Tick + enemy.Runner.LocalAlpha;
            return Mathf.RoundToInt((currentTick - interpolationTick) * enemy.Runner.DeltaTime * 1000f);
        }

        private float GetDistanceToTarget(Enemy enemy)
        {
            if (enemy.Blackboard.Target.IsValid == false)
                return 0f;

            var targetObject = enemy.Runner.FindObject(enemy.Blackboard.Target);
            return targetObject != null ? Vector3.Distance(targetObject.transform.position, enemy.KCC.Position) : 0f;
        }
    }
}
