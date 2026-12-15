using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a collectible health pickup that restores the player's health when collected.
    /// </summary>
    public class HealthPickup : Pickup
    {
        [SerializeField, Tooltip("Amount of health to restore when collected")]
        private int _heal = 20;

        protected override bool CanPickup(Player player)
        {
            return true;
        }

        protected override void ApplyPickup(Player player)
        {
            player.Health.Heal(_heal);
        }
    }
}
