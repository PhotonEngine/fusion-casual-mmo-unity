#define FUSION_PLUGIN

namespace FusionCasualMMO
{
    using UnityEngine;
    using UnityEditor;
    using UnityEditor.Overlays;
    using UnityEditor.Toolbars;
    using Fusion.Editor;

    [Overlay(typeof(SceneView), "MMO")]
    public class ProjectToolbarOverlay : ToolbarOverlay
    {
        public static FusionPluginProjectSettings PluginSettings => AssetDatabase.LoadAssetAtPath<FusionPluginProjectSettings>("Assets/Settings/FusionPluginSettings.asset");

        ProjectToolbarOverlay() : base(OpenProjectButton.ID, ExportCodeButton.ID, ExportPrefabsAndScenesButton.ID, BuildAndRunServerButton.ID)
        {
        }
    }

    [EditorToolbarElement(ID, typeof(SceneView))]
    public class OpenProjectButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(OpenProjectButton);

        public OpenProjectButton()
        {
            icon = EditorGUIUtility.IconContent("d_Folder Icon").image as Texture2D;
            tooltip = "Open Fusion Server Plugin Project.";

            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.OpenProject();
#endif
        }
    }

    [EditorToolbarElement(ID, typeof(SceneView))]
    public class ExportCodeButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(ExportCodeButton);

        public ExportCodeButton()
        {
            icon = EditorGUIUtility.IconContent("d_cs Script Icon").image as Texture2D;
            tooltip = "Export Code to Fusion Server Plugin.";

            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.ExportCode();
#endif
        }
    }

    [EditorToolbarElement(ID, typeof(SceneView))]
    public class ExportPrefabsAndScenesButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(ExportPrefabsAndScenesButton);

        public ExportPrefabsAndScenesButton()
        {
            icon = EditorGUIUtility.IconContent("d_Prefab On Icon").image as Texture2D;
            tooltip = "Export Prefabs & Scenes to Fusion Server Plugin.";

            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.ExportPrefabsAndScenes();
#endif
        }
    }

    [EditorToolbarElement(ID, typeof(SceneView))]
    public class BuildAndRunServerButton : EditorToolbarButton
    {
        public const string ID = nameof(ProjectToolbarOverlay) + "." + nameof(BuildAndRunServerButton);

        public BuildAndRunServerButton()
        {
            icon = EditorGUIUtility.IconContent("ParticleSystemForceField Gizmo").image as Texture2D;
            tooltip = "Build & Run Fusion Server.";

            clicked -= OnClick;
            clicked += OnClick;
        }

        private void OnClick()
        {
#if FUSION_PLUGIN
            ProjectToolbarOverlay.PluginSettings.BuildAndRun();
#endif
        }
    }
}
