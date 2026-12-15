using System;
using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a data container for player progression.
    /// Used to define XP requirements and other properties for each level.
    /// </summary>
    [CreateAssetMenu(fileName = "ProgressData", menuName = "Fusion Casual MMO/Progress Data", order = 0)]
    [PluginAssetExportSettings(PluginExportOptions.Export)]
    public class ProgressData : ScriptableObject
    {
        [SerializeField]
        private LevelData[] _levels;

        public LevelData GetLevelData(int levelIndex)
        {
            if (levelIndex <= 0)
                return _levels[0];

            if (levelIndex >= _levels.Length)
                return _levels[^1];

            return _levels[levelIndex];
        }
    }

    /// <summary>
    /// Represents the data for a specific level, such as XP requirements.
    /// </summary>
    [Serializable]
    public class LevelData
    {
        public int XP = 100;
    }
}
