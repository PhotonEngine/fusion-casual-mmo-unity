namespace FusionCasualMMO
{
    using UnityEngine;
    using Fusion;

    /// <summary>
    /// This is an optimized variant of NetworkTransform for static objects:
    /// - Stores world space position in network buffer (NetworkTRSPData) - this ensures compatibility with Area of Interest while nested in the game object hierarchy.
    /// - Skips execution of read/write/interpolation which saves CPU performance and allows the component to be used on hundreds of objects with less impact.
    /// - The object is synchronized only once upon spawn and cannot move during the session.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StaticNetworkTransform : NetworkTRSP
    {
        public override void Spawned()
        {
            if (HasStateAuthority == true)
            {
                transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
                State.Position = position;
                State.Rotation = rotation;
            }
            else
            {
                transform.SetPositionAndRotation(State.Position, State.Rotation);
            }
        }
    }
}
