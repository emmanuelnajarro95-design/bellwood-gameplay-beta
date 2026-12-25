#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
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
        public static void BuildAndroid()
        {
            Debug.Log("[AlienGenesis CI] Preparing generated assets and scenes...");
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

            const string outputPath = "Builds/Android/GalvanRebuild.apk";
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
