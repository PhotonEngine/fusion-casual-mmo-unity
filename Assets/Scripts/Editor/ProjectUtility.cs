using UnityEngine;
using UnityEditor;

namespace FusionCasualMMO
{
    using System.Collections.Generic;

    public static class ProjectUtility
    {
        [MenuItem("Assets/Open Server Plugin")]
        public static void OpenServerPlugin()
        {
            Application.OpenURL($"{Application.dataPath}/../Fusion.Plugin/Fusion.Plugin.Custom.sln");
        }

        [MenuItem("Tools/Fusion Casual MMO/Reserialize All Prefabs")]
        public static void ReserializeAllPrefabs()
        {
            int count = 0;

            foreach (string prefabPath in GetAllAssets(".prefab"))
            {
                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (PrefabUtility.IsPartOfImmutablePrefab(prefabAsset) == false)
                {
                    Debug.Log($"Reserializing {prefabPath}", prefabAsset);
                    PrefabUtility.SavePrefabAsset(prefabAsset);
                    ++count;
                }
            }

            Debug.LogWarning($"Reserialized {count} prefabs");
        }

        private static string[] GetAllAssets(string suffix)
        {
            List<string> assetPaths = new List<string>();
            foreach (string assetPath in AssetDatabase.GetAllAssetPaths())
            {
                if (assetPath.EndsWith(suffix) == true)
                {
                    assetPaths.Add(assetPath);
                }
            }

            return assetPaths.ToArray();
        }
    }
}
