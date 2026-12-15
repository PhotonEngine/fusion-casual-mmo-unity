using Fusion;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Sensor that checks if an enemy has direct line of sight to its target using NavMesh raycasting.
    /// </summary>
    public class LineOfSightSensor : EnemySensor
    {
        protected override void OnProcess(NetworkRunner runner)
        {
            var blackboard = Owner.Blackboard;

            // Reset line of sight flag at the start of each check
            blackboard.HasLineOfSight = false;

            if (blackboard.Target.IsValid == false)
                return;

            var target = runner.FindObject(blackboard.Target);
            if (target == null)
                return;

            // Use NavMesh raycast to check for obstacles between enemy and target
            bool blocked = NavMesh.Raycast(Owner.KCC.Position, target.transform.position, out _, NavMesh.AllAreas);
            Owner.Blackboard.HasLineOfSight = blocked == false;
        }
    }
}
