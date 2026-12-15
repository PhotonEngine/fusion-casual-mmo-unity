using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Interface for interactable objects in the game world. Defines the contract for objects that players can interact with,
    /// such as NPCs, items, or environmental elements.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>
        /// The display name of the interactable object.
        /// </summary>
        public string    Name      { get; }

        /// <summary>
        /// The world position of the interactable object.
        /// </summary>
        public Vector3   Position  { get; }

        /// <summary>
        /// Determines if a player can interact with this object.
        /// </summary>
        /// <param name="player">The player attempting to interact</param>
        /// <returns>True if the player can interact, false otherwise</returns>
        public bool CanInteract(Player player) => true;

        /// <summary>
        /// Handles the interaction between a player and this object.
        /// </summary>
        /// <param name="player">The player who is interacting with the object</param>
        public void Interact(Player player);
    }
}
