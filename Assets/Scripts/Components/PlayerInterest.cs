using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Manages the player's area of interest for network optimization. Updates the area based on player movement and rotation,
    /// ensuring efficient network updates for nearby entities.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class PlayerInterest : NetworkBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Radius of the area of interest around the player")]
        private float _interestRadius = 60f;
        [SerializeField, Tooltip("Distance forward from player position where the interest area is centered")]
        private float _interestCenterOffset = 20f;
        [SerializeField, Tooltip("Minimum distance the player must move to trigger an area update")]
        private float _minMoveDelta = 2f;
        [SerializeField, Tooltip("Minimum angle the player must rotate to trigger an area update")]
        private float _minRotationDelta = 10f;

        private Player _player;

        private Vector3 _lastInterestPosition;
        private Vector3 _lastInterestKCCPosition;
        private float _lastInterestAngle;

        // NetworkBehaviour INTERFACE

        public override void Spawned()
        {
            _player = GetComponent<Player>();
            UpdateAreaOfInterest();
        }

        public override void FixedUpdateNetwork()
        {
            // Only update area if player has moved or rotated beyond threshold
            if (Vector3.SqrMagnitude(_player.KCC.Position - _lastInterestKCCPosition) > _minMoveDelta * _minMoveDelta
                || Mathf.Abs(Mathf.DeltaAngle(_player.Input.CurrentInput.LookRotation.y, _lastInterestAngle)) > _minRotationDelta)
            {
                UpdateAreaOfInterest();
            }
        }

        // PRIVATE METHODS

        /// <summary>
        /// Updates the player's area of interest based on current position and rotation.
        /// The area is centered slightly in front of the player to account for look direction.
        /// </summary>
        private void UpdateAreaOfInterest()
        {
            _lastInterestAngle = _player.Input.CurrentInput.LookRotation.y;
            _lastInterestKCCPosition = _player.KCC.Position;
            _lastInterestPosition = _lastInterestKCCPosition + Quaternion.Euler(0f, _lastInterestAngle, 0f) * Vector3.forward * _interestCenterOffset;

            Runner.ClearPlayerAreaOfInterest(Object.StateAuthority);
            Runner.AddPlayerAreaOfInterest(Object.StateAuthority, _lastInterestPosition, _interestRadius);
        }

        // DEBUG

        private void OnDrawGizmosSelected()
        {
            if (HasStateAuthority == false)
                return;

            // Visualize the area of interest in the editor
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(_lastInterestPosition, _interestRadius);
            Gizmos.color = Color.white;
        }
    }
}
