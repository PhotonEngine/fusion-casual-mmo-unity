using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a spawn location for enemies in the game world.
    /// </summary>
    public class SpawnPoint : MonoBehaviour
    {
        [Tooltip("The radius within which enemies can spawn around this point")]
        public float SpawnRadius;

        // DEBUG

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, SpawnRadius);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * (SpawnRadius + 1f));
        }
    }
}
