#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Expands the compressed CC0 robot asset into normal Unity assets before scene generation/build.
/// The FBX and textures are stored as base64 source files outside Assets so Unity does not
/// mistake the transport files for runtime content.
/// </summary>
[InitializeOnLoad]
public static class RobotAssetBootstrap
{
    public const string ModelPath = "Assets/BellwoodBeta/Characters/Robot/blocky_08_robot.fbx";
    private const string PalettePath = "Assets/BellwoodBeta/Characters/Robot/blocky_palette.png";
    private const string EmissivePath = "Assets/BellwoodBeta/Characters/Robot/blocky_palette_emissive.png";
    private const string MaterialPath = "Assets/BellwoodBeta/Characters/Robot/GALVAN_RobotPalette.mat";
    private static bool importing;

    static RobotAssetBootstrap()
    {
        EditorApplication.delayCall += EnsureAssets;
    }

    public static void EnsureAssets()
    {
        if (importing) return;
        importing = true;
        try
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string sourceRoot = Path.Combine(projectRoot, "ExternalAssets", "robot");
            Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "BellwoodBeta", "Characters", "Robot"));

            DecodeIfMissing(Path.Combine(sourceRoot, "blocky_08_robot.fbx.base64"), ModelPath);
            DecodeIfMissing(Path.Combine(sourceRoot, "blocky_palette.png.base64"), PalettePath);
            DecodeIfMissing(Path.Combine(sourceRoot, "blocky_palette_emissive.png.base64"), EmissivePath);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigurePaletteImport(PalettePath);
            ConfigurePaletteImport(EmissivePath);

            ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.animationType != ModelImporterAnimationType.Legacy)
                {
                    importer.animationType = ModelImporterAnimationType.Legacy;
                    changed = true;
                }
                if (!importer.importAnimation)
                {
                    importer.importAnimation = true;
                    changed = true;
                }
                if (importer.globalScale != 1f)
                {
                    importer.globalScale = 1f;
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }

            EnsureRobotMaterial();
            AssetDatabase.SaveAssets();
        }
        catch (Exception ex)
        {
            Debug.LogError("GALVAN robot asset setup failed: " + ex);
        }
        finally
        {
            importing = false;
        }
    }


    private static void ConfigurePaletteImport(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            changed = true;
        }
        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
    }

    private static void DecodeIfMissing(string sourcePath, string assetPath)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string fullAssetPath = Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        if (File.Exists(fullAssetPath)) return;

        if (!File.Exists(sourcePath))
        {
            Debug.LogWarning("GALVAN robot source file is missing: " + sourcePath);
            return;
        }

        string encoded = File.ReadAllText(sourcePath).Trim();
        byte[] bytes = Convert.FromBase64String(encoded);
        Directory.CreateDirectory(Path.GetDirectoryName(fullAssetPath));
        File.WriteAllBytes(fullAssetPath, bytes);
    }

    private static void EnsureRobotMaterial()
    {
        Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
        Texture2D emissive = AssetDatabase.LoadAssetAtPath<Texture2D>(EmissivePath);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

        if (material == null)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            if (shader == null) return;

            material = new Material(shader);
            material.name = "GALVAN Robot Palette";
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        if (palette != null) material.mainTexture = palette;
        if (emissive != null && material.HasProperty("_EmissionMap"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", emissive);
            material.SetColor("_EmissionColor", Color.white);
        }
        EditorUtility.SetDirty(material);
    }

    public static GameObject LoadRobotPrefab()
    {
        EnsureAssets();
        return AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
    }

    public static Material LoadRobotMaterial()
    {
        EnsureAssets();
        return AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
    }

    public static void ConfigureLegacyAnimations(Animation animation)
    {
        if (animation == null) return;

        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .Where(c => c != null && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)
                && ContainsAny(c.name, "idle", "walk", "run", "jump", "fall", "wave", "cheer", "dance", "punch"))
            .ToArray();

        foreach (AnimationClip clip in clips)
        {
            if (animation.GetClip(clip.name) == null)
                animation.AddClip(clip, clip.name);

            bool looping = ContainsAny(clip.name, "idle", "walk", "run", "fall", "wave", "cheer", "dance");
            AnimationState state = animation[clip.name];
            if (state != null) state.wrapMode = looping ? WrapMode.Loop : WrapMode.Once;
        }

        AnimationClip idle = clips.FirstOrDefault(c => c.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0);
        if (idle != null)
        {
            animation.clip = idle;
            animation.playAutomatically = true;
            animation.Play(idle.name);
        }
    }

    private static bool ContainsAny(string value, params string[] tokens)
    {
        foreach (string token in tokens)
            if (value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        return false;
    }
}

public sealed class GalvanRobotBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => -10000;

    public void OnPreprocessBuild(BuildReport report)
    {
        RobotAssetBootstrap.EnsureAssets();
        BuildBetaScene.CreateOrRebuildScene();
    }
}
#endif
