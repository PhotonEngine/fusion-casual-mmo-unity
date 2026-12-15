using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    public static class VectorExtensions
    {
        public static Vector3 X0Y(this Vector2 v)
        {
            return new Vector3(v.x, 0f, v.y);
        }

        public static Vector3 OnlyXZ(this Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }
    }
}
