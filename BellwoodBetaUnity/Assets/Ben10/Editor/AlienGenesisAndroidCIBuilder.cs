#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AlienGenesis.EditorTools
{
    /// <summary>
    /// CI entry point: generates the project's scenes/assets, configures Android,
    /// then exports an ARM64 APK for GitHub Actions.
    /// </summary>
    public static class AlienGenesisAndroidCIBuilder
    {
        [Serializable] private sealed class MaterialEntry { public string texture; }

        [Serializable] private sealed class MaterialEntries { public MaterialEntry[] items; }

        private static void ValidateRequiredAssets()
        {
            string[] required =
            {
                "Assets/Ben10/Map/map_chunks.bytes",
                "Assets/Ben10/Map/map_meta.json",
                "Assets/Ben10/Map/materials.json",
                "Assets/Resources/Ben10/Characters/ben_mesh.bytes",
                "Assets/Resources/Ben10/Characters/ben_anims.bytes",
                "Assets/Resources/Ben10/Characters/gwen_mesh.bytes",
                "Assets/Resources/Ben10/Characters/gwen_anims.bytes",
                "Assets/Resources/Ben10/UI/logo.png",
                "Assets/Resources/Ben10/UI/glow.png",
                "Assets/Resources/Ben10/Audio/music_title.wav",
                "Assets/Resources/Ben10/Audio/music_game.wav"
            };

            foreach (string path in required)
                if (!File.Exists(path))
                    throw new BuildFailedException("Required project asset is missing: " + path);

            string json = File.ReadAllText("Assets/Ben10/Map/materials.json");
            MaterialEntry[] entries = JsonUtility.FromJson<MaterialEntries>("{\\"items\\":" + json + "}").items;
            if (entries == null || entries.Length == 0)
                throw new BuildFailedException("Map materials.json is empty or invalid.");

            foreach (MaterialEntry entry in entries)
            {
                string texturePath = "Assets/Ben10/Map/Textures/" + entry.texture;
                if (string.IsNullOrWhiteSpace(entry.texture) || !File.Exists(texturePath))
                    throw new BuildFailedException("Map texture referenced by materials.json is missing: " + texturePath);
            }

            Debug.Log("[AlienGenesis CI] Asset validation passed: " + entries.Length +
                      " map materials and their referenced textures are present.");
        }

        public static void BuildAndroid()
        {
            Debug.Log("[AlienGenesis CI] Validating assets and preparing generated scenes...");
            ValidateRequiredAssets();
            Ben10Builder.BuildAll(false);

            // BuildAll logs exceptions internally, so validate its expected outputs.
            if (!File.Exists("Assets/Scenes/Title.unity") ||
                !File.Exists("Assets/Scenes/Game.unity"))
            {
                throw new BuildFailedException(
                    "Ben10Builder did not generate the Title and Game scenes. Check the Unity Console logs.");
            }

            Ben10Builder.ConfigureAndroid();

            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new BuildFailedException("No enabled scenes were registered in Build Settings.");

            string outputPath = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Builds", "Android", "GalvanRebuild.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log("[AlienGenesis CI] Building Android APK...");
            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    "Android build failed: " + report.summary.totalErrors + " error(s).");
            }

            Debug.Log("[AlienGenesis CI] APK created: " + outputPath +
                      " (" + report.summary.totalSize + " bytes)");
        }
    }
}
#endif
