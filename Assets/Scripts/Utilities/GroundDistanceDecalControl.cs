using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FusionCasualMMO
{
    /// <summary>
    /// Controls a decal projector's size based on its distance from the ground.
    /// The decal will scale down as it gets closer to the ground, creating a dynamic visual effect.
    /// Used for local player ground circle
    /// </summary>
    public class GroundDistanceDecalControl : MonoBehaviour
    {
        [SerializeField]
        private LayerMask _groundCheckMask;
        [SerializeField]
        private Vector2 _distanceRange = new(1f, 2f);
        [SerializeField]
        private Vector2 _sizeRangeMultiplier = new(1f, 0.5f);

        private DecalProjector _projector;
        private Vector3 _startSize;

        private void Awake()
        {
            _projector = GetComponent<DecalProjector>();
            _startSize = _projector.size;
        }

        private void Update()
        {
            float distance = float.MaxValue;
            if (Physics.Raycast(transform.position, transform.forward, out var hitInfo, _distanceRange.y, _groundCheckMask))
            {
                distance = hitInfo.distance;
            }

            // Scale the decal size based on distance using a linear mapping
            _projector.size = _startSize * MathUtility.Map(_distanceRange, _sizeRangeMultiplier, distance);
        }
    }
}
