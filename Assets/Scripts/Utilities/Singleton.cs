using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// A generic singleton pattern implementation for Unity MonoBehaviours.
    /// Ensures only one instance of a MonoBehaviour exists throughout the game's lifecycle.
    /// The singleton instance is automatically created and persists across scene loads.
    /// </summary>
    public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        public static T Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this as T;
            DontDestroyOnLoad(gameObject);
        }
    }
}
