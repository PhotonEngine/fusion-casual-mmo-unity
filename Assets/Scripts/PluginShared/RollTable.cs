using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// A scriptable object that defines a roll table for randomly selecting a prefab based on weighted probabilities.
    /// Useful for loot drops, spawn selection, or other randomized systems.
    /// </summary>
    [CreateAssetMenu(fileName = "RollTable", menuName = "Fusion Casual MMO/Roll Table", order = 0)]
    [PluginAssetExportSettings(PluginExportOptions.Export)]
    public class RollTable : ScriptableObject
    {
        public RollData[] Entries;

        public NetworkObject Roll()
        {
            int totalProbability = 0;

            // Calculate the total weight of all entries
            for (int i = 0; i < Entries.Length; i++)
            {
                totalProbability += Entries[i].Probability;
            }

            // If total probability is zero or less, no roll can be made
            if (totalProbability <= 0)
                return null;

            int targetProbability = UnityEngine.Random.Range(0, totalProbability);
            int currentProbability = 0;

            // Iterate through the entries to find the matching roll
            for (int i = 0; i < Entries.Length; i++)
            {
                currentProbability += Entries[i].Probability;

                if (targetProbability < currentProbability)
                {
                    return Entries[i].Prefab;
                }
            }

            return null;
        }
    }

    [System.Serializable]
    public class RollData
    {
        public NetworkObject Prefab;
        public int Probability = 1;
    }
}
