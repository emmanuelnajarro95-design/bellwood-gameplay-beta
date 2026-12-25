#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace AlienGenesis.EditorTools
{
    /// <summary>
    /// Unity Build Automation hook for the GALVAN Android target.
    /// Configure this method as the target's Pre-Export Method:
    /// AlienGenesis.EditorTools.GalvanUnityCloudBuild.PreExport
    /// </summary>
    public static class GalvanUnityCloudBuild
    {
        public static void PreExport()
        {
            Debug.Log("[GALVAN UBA] Starting pre-export preparation.");

            // Build Automation must already be configured for Android.
            // Do not switch targets or call BuildPipeline.BuildPlayer here:
            // UBA performs the actual player build after this hook returns.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                throw new BuildFailedException(
                    "[GALVAN UBA] The Build Automation target must be Android.");
            }

            string assets = Application.dataPath;
            string[] required =
            {
                Path.Combine(assets, "Ben10/Map/map_chunks.bytes"),
                Path.Combine(assets, "Ben10/Map/map_meta.json"),
                Path.Combine(assets, "Ben10/Map/materials.json"),
                Path.Combine(assets, "Resources/Ben10/Characters/ben_mesh.bytes"),
                Path.Combine(assets, "Resources/Ben10/Characters/ben_anims.bytes"),
                Path.Combine(assets, "Resources/Ben10/Characters/gwen_mesh.bytes"),
                Path.Combine(assets, "Resources/Ben10/Characters/gwen_anims.bytes"),
                Path.Combine(assets, "Resources/Ben10/UI/logo.png"),
                Path.Combine(assets, "Resources/Ben10/UI/glow.png"),
                Path.Combine(assets, "Resources/Ben10/Audio/music_title.wav"),
                Path.Combine(assets, "Resources/Ben10/Audio/music_game.wav")
            };

            foreach (string path in required)
            {
                if (!File.Exists(path))
                {
                    throw new BuildFailedException(
                        "[GALVAN UBA] Required project file is missing: " + path);
                }
            }

            // Create/import materials, generated game data, and the Title/Game scenes.
            // BuildAll(false) propagates errors in batch mode instead of hiding them.
            Ben10Builder.BuildAll(false);

            // Apply the Android player settings after generated content is ready.
            PlayerSettings.productName = "Ben 10 Alien Genesis";
            PlayerSettings.companyName = "Fan Project";
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Android, "com.fanproject.aliengenesis");
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (!enabledScenes.Contains("Assets/Scenes/Title.unity") ||
                !enabledScenes.Contains("Assets/Scenes/Game.unity"))
            {
                throw new BuildFailedException(
                    "[GALVAN UBA] Title.unity and Game.unity must both be enabled in Build Settings.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[GALVAN UBA] Pre-export complete. UBA can now build the Android ARM64 player.");
        }
    }
}
#endif
