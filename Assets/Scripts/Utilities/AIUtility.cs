using UnityEngine;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Utility class providing common AI navigation and positioning functions for NavMesh-based movement.
    /// </summary>
    public static class AIUtility
    {
        /// <summary>
        /// Attempts to snap a position to the nearest valid NavMesh point using a two-step approach for better performance.
        /// </summary>
        /// <param name="position">The position to snap (modified in place if successful)</param>
        /// <param name="maxDistance">Maximum distance to search for a valid NavMesh point</param>
        /// <returns>True if successfully snapped to NavMesh, false otherwise</returns>
        public static bool SnapToNavMesh(ref Vector3 position, float maxDistance)
        {
            float minSnapDistance = 0.5f;

            // First try a very short snap as it is much more performant
            if (NavMesh.SamplePosition(position, out var hit, minSnapDistance, NavMesh.AllAreas))
            {
                position = hit.position;
                return true;
            }

            if (minSnapDistance >= maxDistance)
                return false;

            // Next try maxDistance snap
            if (NavMesh.SamplePosition(position, out hit, maxDistance, NavMesh.AllAreas))
            {
                position = hit.position;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Calculates a position along the line of sight between origin and destination, ensuring a minimum distance from NavMesh edges.
        /// </summary>
        /// <param name="origin">Starting position</param>
        /// <param name="destination">Target position</param>
        /// <param name="minDistanceFromEdge">Minimum distance to maintain from NavMesh edges</param>
        /// <returns>Adjusted position that maintains minimum distance from NavMesh edges</returns>
        public static Vector3 GetLineOfSightPosition(Vector3 origin, Vector3 destination, float minDistanceFromEdge = 1f)
        {
            if (NavMesh.Raycast(origin, destination, out var hit, NavMesh.AllAreas) == false)
                return destination;

            if (hit.distance < minDistanceFromEdge)
                return origin;

            var direction = hit.position - origin;
            return hit.position - direction.normalized * minDistanceFromEdge;
        }

        /// <summary>
        /// Generates a random position within a specified radius range that maintains line of sight and minimum distance from NavMesh edges.
        /// </summary>
        /// <param name="origin">Center point for random position generation</param>
        /// <param name="minRadius">Minimum distance from origin</param>
        /// <param name="maxRadius">Maximum distance from origin</param>
        /// <param name="minDistanceFromEdge">Minimum distance to maintain from NavMesh edges</param>
        /// <returns>Valid random position that maintains minimum distance from NavMesh edges</returns>
        public static Vector3 RandomLineOfSightPosition(Vector3 origin, float minRadius, float maxRadius, float minDistanceFromEdge = 1f)
        {
            var randomDirection = Random.insideUnitCircle.normalized.X0Y() * Random.Range(minRadius, maxRadius);
            var destination = GetLineOfSightPosition(origin, origin + randomDirection, minDistanceFromEdge);

            if (Vector3.SqrMagnitude(destination - origin) > minRadius * minRadius)
                return destination;

            // Too close to the NavMesh edge. Try in the opposite direction.
            return GetLineOfSightPosition(origin, origin - randomDirection, minDistanceFromEdge);
        }
    }
}
