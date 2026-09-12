using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SSB.EditorTools
{
    public class QuickLightingFix
    {
        [MenuItem("Tools/SSB/Set All Scenes to Skybox (0.66)")]
        public static void UpdateLighting()
        {
            // Optional: Ask for confirmation before modifying 120 scenes
            if (!EditorUtility.DisplayDialog("Batch Update Lighting",
                "This will open and save ALL scenes in your Build Settings, setting the Environment Lighting to Skybox with an Intensity of 0.66. Continue?",
                "Yes, Do It", "Cancel"))
            {
                return;
            }

            int updatedCount = 0;

            // Loop through every scene checked in File > Build Settings
            for (int i = 0; i < EditorBuildSettings.scenes.Length; i++)
            {
                var buildScene = EditorBuildSettings.scenes[i];

                // Skip scenes that are unchecked in the build menu
                if (!buildScene.enabled) continue;

                // Open the scene in the background
                Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);

                // Apply the exact RenderSettings
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 0.66f;

                // Save the changes to the disk
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                updatedCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[LightingFix] Successfully updated {updatedCount} scenes to Skybox Source with 0.66 Intensity.");
        }
    }
}