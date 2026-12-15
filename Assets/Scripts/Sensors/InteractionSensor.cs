using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Handles detection and prioritization of interactable objects in the player's vicinity.
    /// Uses a weighted scoring system based on distance and player's look direction to determine
    /// the most relevant interactable object.
    /// </summary>
    public class InteractionSensor : PlayerSensor
    {
        // PRIVATE MEMBERS

        [SerializeField, Tooltip("Maximum distance to check for interactable objects")]
        private float _maxRadius = 3f;
        [SerializeField, Tooltip("Weight multiplier for the player's look direction when scoring interactables")]
        private float _directionWeight = 3f;
        [SerializeField, Tooltip("Layer mask to filter which objects can be interacted with")]
        private LayerMask _interactionLayer;

        private Collider[] _colliders = new Collider[8];

        // Sensor INTERFACE

        protected override void OnProcess(NetworkRunner runner)
        {
            // Get the player's look direction in world space
            var lookDirection = Quaternion.Euler(0f, Owner.Input.CurrentInput.LookRotation.y, 0f) * Vector3.forward;

            // Find all colliders within the interaction radius
            int hitCount = runner.GetPhysicsScene().OverlapSphere(Owner.KCC.Position, _maxRadius, _colliders, _interactionLayer, QueryTriggerInteraction.UseGlobal);

            IInteractable bestInteractable = null;
            float bestValue = float.MinValue;

            // Score each interactable based on distance and look direction
            for (int i = 0; i < hitCount; i++)
            {
                var interactable = _colliders[i].GetComponent<IInteractable>();
                if (interactable == null || interactable.CanInteract(Owner) == false)
                    continue;

                var dirToInteractable = _colliders[i].transform.position - Owner.KCC.Position;
                float distance = dirToInteractable.magnitude;

                dirToInteractable /= distance; // Normalize

                // Calculate score based on distance and alignment with look direction
                float value = _maxRadius - distance;
                value += Vector3.Dot(dirToInteractable, lookDirection) * _directionWeight;

                // Give a small bonus to the current interactable to prevent flickering
                if (interactable == Owner.Desires.Interactable)
                {
                    value += 0.1f;
                }

                if (value > bestValue)
                {
                    bestInteractable = interactable;
                    bestValue = value;
                }
            }

            // Update the player's desired interactable
            Owner.Desires.Interactable = bestInteractable;
        }
    }
}
