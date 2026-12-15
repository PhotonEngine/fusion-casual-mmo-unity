using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a collectible coin pickup that adds currency to the player's inventory when collected.
    /// </summary>
    public class CoinPickup : Pickup
    {
        [SerializeField, Tooltip("Amount of currency to add to the player's inventory when this coin is collected")]
        private int _coins = 1;

        protected override bool CanPickup(Player player)
        {
            return true;
        }

        protected override void ApplyPickup(Player player)
        {
            player.AddCoins(_coins);
        }
    }
}
