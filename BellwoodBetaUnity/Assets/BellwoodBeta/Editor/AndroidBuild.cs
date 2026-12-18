#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BellwoodAndroidBuild
{
    public static void ConfigureAndroidPlayer()
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.fanproject.galvanrebuild");
        PlayerSettings.productName = "GALVAN Rebuild Prototype";
        PlayerSettings.companyName = "Independent Fan Project";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
    }

    [MenuItem("GALVAN Rebuild/Build Android APK")]
    public static void Build()
    {
        BuildBetaScene.CreateOrRebuildScene();
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        ConfigureAndroidPlayer();

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
            throw new Exception("No hay escenas habilitadas para compilar.");

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outputPath = Path.Combine(projectRoot, "Builds", "Android", "GalvanRebuild.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("La compilación Android falló: " + report.summary.result);

        Debug.Log("APK generado: " + Path.GetFullPath(outputPath));
    }
}

public sealed class BellwoodAndroidBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;

        BuildBetaScene.CreateOrRebuildScene();
        BellwoodAndroidBuild.ConfigureAndroidPlayer();
    }
}
#endif
