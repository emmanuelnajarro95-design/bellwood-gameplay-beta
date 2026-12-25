using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using AlienGenesis;

namespace AlienGenesis.EditorTools
{
    /// <summary>Menu Ben10 &gt; Construir TODO: importa texturas, crea materiales, escenas y configura URP/agua.</summary>
    public static class Ben10Builder
    {
        const string MapDir = "Assets/Ben10/Map";
        const string ResDir = "Assets/Resources/Ben10";
        const string TitleScene = "Assets/Scenes/Title.unity";
        const string GameScene = "Assets/Scenes/Game.unity";

        [Serializable] class MatItem { public string name; public string texture; public bool alpha; }
        [Serializable] class MatList { public MatItem[] items; }

        [InitializeOnLoadMethod]
        static void AutoBuildOnFirstOpen()
        {
            if (Application.isBatchMode) return;
            if (SessionState.GetBool("ag_boot", false)) return;
            int ticks = 0;
            EditorApplication.CallbackFunction tick = null;
            tick = delegate
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (++ticks < 30) return;                                   // deja que termine el arranque del editor
                EditorApplication.update -= tick;
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!Directory.Exists(MapDir)) return;
                if (File.Exists(TitleScene) && File.Exists("Assets/Resources/Ben10/GameAssets.asset")) return;   // ya construido
                if (SessionState.GetBool("ag_boot", false)) return;
                SessionState.SetBool("ag_boot", true);
                Debug.Log("[Ben10] Primera apertura: preparando el proyecto automaticamente (materiales, escenas, URP, agua)...");
                BuildAll(false);
            };
            EditorApplication.update += tick;
        }

        [MenuItem("Ben10/Construir TODO", priority = 0)]
        public static void BuildAllMenu() { BuildAll(true); }

        static bool buildFailed;

        public static void BuildAll(bool interactive)
        {
            buildFailed = false;
            try
            {
                Step("Importando archivos...", 0.02f);
                AssetDatabase.Refresh();
                Step("Render URP...", 0.05f);
                EnsureUrpAsset();
                Step("Texturas y audio...", 0.1f);
                ConfigureImporters();
                Step("Materiales del mapa...", 0.3f);
                Material[] mapMats = BuildMapMaterials();
                Step("Materiales de personajes y efectos...", 0.6f);
                BuildCharacterMaterials();
                Material glow = BuildFxMaterials(out Material coreSolid);
                Material fallback = BuildWaterFallback();
                Step("Datos del juego...", 0.75f);
                BuildGameAssets(mapMats, glow, coreSolid, fallback);
                Step("Agua y render...", 0.85f);
                SetupRendering();
                Step("Escenas...", 0.93f);
                BuildScenes();
                ConfigurePlayer();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.ClearProgressBar();
                EditorSceneManager.OpenScene(TitleScene);
                Debug.Log("[Ben10] Proyecto listo. La escena 'Title' esta abierta: pulsa Play.");
                if (interactive) EditorUtility.DisplayDialog("Ben 10: Alien Genesis", "Listo. Pulsa Play (escena Title).", "OK");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                buildFailed = true;
                Debug.LogError("[Ben10] Error al construir: " + e);
                if (interactive) EditorUtility.DisplayDialog("Ben 10: Alien Genesis", "Hubo un error: " + e.Message + "\nMira la consola para mas detalles.", "OK");
            }
        }

        /// <summary>Si el proyecto no trae un asset de URP (no se creo con la plantilla), crea uno y lo activa.</summary>
        static void EnsureUrpAsset()
        {
            try
            {
                if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;
                Directory.CreateDirectory("Assets/Ben10/Settings");
                var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, "Assets/Ben10/Settings/Ben10_Renderer.asset");
                var asset = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(asset, "Assets/Ben10/Settings/Ben10_URP.asset");
                GraphicsSettings.defaultRenderPipeline = asset;
                int prevLevel = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = asset;
                }
                QualitySettings.SetQualityLevel(prevLevel, false);
                AssetDatabase.SaveAssets();
                Debug.Log("[Ben10] Se creo y activo un asset de URP en Assets/Ben10/Settings.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ben10] No se pudo crear el asset de URP automaticamente: " + e.Message +
                                 "\nSolucion: Edit > Project Settings > Graphics > Default Render Pipeline y elige un URP asset (o crea el proyecto con la plantilla Universal 3D).");
            }
        }

        static void Step(string text, float p) { EditorUtility.DisplayProgressBar("Ben10", text, p); }

        // ------------------------------------------------------------------ importadores
        static void ConfigureImporters()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MapDir + "/Textures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear;
                ti.anisoLevel = 4;
                ti.maxTextureSize = 256;
                ti.textureCompression = TextureImporterCompression.Compressed;
                bool leaf = Path.GetFileName(path).StartsWith("leaf_");
                ti.alphaIsTransparency = leaf;
                ti.mipMapsPreserveCoverage = leaf;
                if (leaf) ti.alphaTestReferenceValue = 0.4f;
                ti.SaveAndReimport();
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ResDir + "/Characters" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear;
                ti.anisoLevel = 4;
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ResDir + "/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 2048;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                bool small = tex != null && Mathf.Max(tex.width, tex.height) <= 512;
                ti.textureCompression = small ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ResDir + "/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ai = AssetImporter.GetAtPath(path) as AudioImporter;
                if (ai == null) continue;
                bool music = Path.GetFileNameWithoutExtension(path).StartsWith("music");
                var s = new AudioImporterSampleSettings();
                s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = music ? 0.6f : 0.5f;
                s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                ai.defaultSampleSettings = s;
                ai.forceToMono = true;
                ai.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ materiales
        static Shader Sh(params string[] names)
        {
            foreach (string n in names) { var s = Shader.Find(n); if (s != null) return s; }
            return null;
        }

        static T Replace<T>(string path, T obj) where T : UnityEngine.Object
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }

        static Material[] BuildMapMaterials()
        {
            string json = File.ReadAllText(MapDir + "/materials.json");
            var list = JsonUtility.FromJson<MatList>("{\"items\":" + json + "}");
            var shader = Sh("Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Standard");
            var result = new Material[list.items.Length];
            for (int i = 0; i < list.items.Length; i++)
            {
                var it = list.items[i];
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MapDir + "/Textures/" + it.texture);
                var m = new Material(shader);
                m.name = "mapa_" + i.ToString("000");
                if (tex != null) { m.mainTexture = tex; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); }
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_SpecColor")) m.SetColor("_SpecColor", new Color(0.05f, 0.05f, 0.05f, 1f));
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
                if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);          // las tarjetas de arboles se ven por los dos lados
                if (it.alpha)
                {
                    // hojas con huecos transparentes (alpha clip)
                    if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
                    if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.4f);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.SetOverrideTag("RenderType", "TransparentCutout");
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
                result[i] = Replace(MapDir + "/Materials/mapa_" + i.ToString("000") + ".mat", m);
            }
            return result;
        }

        static void BuildCharacterMaterials()
        {
            var lit = Sh("Universal Render Pipeline/Lit", "Standard");
            foreach (string who in new[] { "ben", "gwen" })
            {
                for (int i = 0; i < 3; i++)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ResDir + "/Characters/" + who + "_tex" + i + ".png");
                    var m = new Material(lit);
                    m.name = who + "_mat" + i;
                    if (tex != null) { m.mainTexture = tex; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); }
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.22f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                    if (who == "gwen" && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
                    Replace(ResDir + "/Characters/" + who + "_mat" + i + ".mat", m);
                }
            }
        }

        static Material MakeAdditive(string name, string texPath)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var legacy = Sh("Legacy Shaders/Particles/Additive", "Mobile/Particles/Additive");
            Shader sh = legacy;
            bool urp = false;
            if (sh == null) { sh = Sh("Universal Render Pipeline/Particles/Unlit"); urp = sh != null; }
            if (sh == null) sh = Sh("Sprites/Default");
            var m = new Material(sh);
            m.name = name;
            if (tex != null) { m.mainTexture = tex; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); }
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            if (urp)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 5f);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 1f);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
            }
            m.renderQueue = 3000;
            return Replace(ResDir + "/Mats/" + name + ".mat", m);
        }

        static Material BuildFxMaterials(out Material coreSolid)
        {
            var glow = MakeAdditive("fx_glow", ResDir + "/UI/glow.png");
            MakeAdditive("fx_ring", ResDir + "/UI/ring.png");
            MakeAdditive("fx_flare", ResDir + "/UI/flare.png");
            MakeAdditive("fx_pad", ResDir + "/UI/pad.png");

            var lit = Sh("Universal Render Pipeline/Lit", "Standard");
            var c = new Material(lit);
            c.name = "core_solid";
            if (c.HasProperty("_BaseColor")) c.SetColor("_BaseColor", new Color(0.1f, 0.4f, 0.15f, 1f));
            if (c.HasProperty("_Smoothness")) c.SetFloat("_Smoothness", 0.7f);
            c.EnableKeyword("_EMISSION");
            if (c.HasProperty("_EmissionColor")) c.SetColor("_EmissionColor", new Color(0.3f, 1f, 0.4f) * 2.2f);
            c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            coreSolid = Replace(ResDir + "/Mats/core_solid.mat", c);
            return glow;
        }

        static Material BuildWaterFallback()
        {
            var lit = Sh("Universal Render Pipeline/Lit", "Standard");
            var m = new Material(lit);
            m.name = "M_Water_Fallback";
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 5f);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 10f);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.08f, 0.42f, 0.55f, 0.72f));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);
            m.renderQueue = 3000;
            return Replace("Assets/Ben10/Water/M_Water_Fallback.mat", m);
        }

        // ------------------------------------------------------------------ GameAssets
        static void BuildGameAssets(Material[] mapMats, Material glow, Material core, Material fallback)
        {
            string path = ResDir + "/GameAssets.asset";
            var ga = AssetDatabase.LoadAssetAtPath<GameAssets>(path);
            bool isNew = ga == null;
            if (isNew) ga = ScriptableObject.CreateInstance<GameAssets>();
            ga.mapChunks = AssetDatabase.LoadAssetAtPath<TextAsset>(MapDir + "/map_chunks.bytes");
            ga.mapMeta = AssetDatabase.LoadAssetAtPath<TextAsset>(MapDir + "/map_meta.json");
            ga.mapMaterials = mapMats;
            ga.waterMaterial = FindWaterMaterial();
            ga.waterFallback = fallback;
            ga.additive = glow;
            ga.coreSolid = core;
            ga.glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ResDir + "/UI/glow.png");
            ga.ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ResDir + "/UI/ring.png");
            if (isNew) { Directory.CreateDirectory(ResDir); AssetDatabase.CreateAsset(ga, path); }
            else EditorUtility.SetDirty(ga);
            if (ga.mapChunks == null) Debug.LogError("[Ben10] No se encontro map_chunks.bytes");
            if (ga.waterMaterial == null) Debug.LogWarning("[Ben10] No se encontro el material de agua (WaterShowcase). Se usara el agua simple.");
        }

        static Material FindWaterMaterial()
        {
            string[] preferred = { "M_Water_LightlyStylized_Plane", "M_Water_StronglyStylized_Plane", "M_Water_Realistic_Plane", "M_Water_Graphic_Plane" };
            foreach (string n in preferred)
                foreach (string guid in AssetDatabase.FindAssets(n + " t:Material"))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if (m != null && m.name == n) return m;
                }
            return null;
        }

        // ------------------------------------------------------------------ URP y agua
        static void SetupRendering()
        {
            var seen = new HashSet<UnityEngine.Object>();
            Action<RenderPipelineAsset> fix = delegate (RenderPipelineAsset a)
            {
                var u = a as UniversalRenderPipelineAsset;
                if (u == null || !seen.Add(u)) return;
                u.supportsCameraDepthTexture = true;
                u.supportsCameraOpaqueTexture = true;
                EditorUtility.SetDirty(u);
            };
            fix(GraphicsSettings.defaultRenderPipeline);
            fix(GraphicsSettings.currentRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++) fix(QualitySettings.GetRenderPipelineAssetAt(i));
            if (seen.Count == 0)
                Debug.LogWarning("[Ben10] No hay un asset de URP activo. Crea el proyecto con la plantilla 'Universal 3D' (Unity 6).");
            try { EditorApplication.ExecuteMenuItem("Water/Set Up Active URP Renderer"); }
            catch (Exception e) { Debug.LogWarning("[Ben10] No se pudo ejecutar la configuracion del agua: " + e.Message); }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ escenas
        static void BuildScenes()
        {
            Directory.CreateDirectory("Assets/Scenes");

            var title = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Titulo").AddComponent<TitleController>();
            EditorSceneManager.SaveScene(title, TitleScene);

            var game = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Juego").AddComponent<GameBootstrap>();
            GameObject sky = null;
            try { sky = SkyWeather.Editor.SkyWeatherMenu.CreateSkyObject(); }
            catch (Exception e) { Debug.LogWarning("[Ben10] No se pudo crear el cielo: " + e.Message); }
            if (sky != null)
            {
                var ctl = sky.GetComponent<SkyWeather.SkyController>();
                if (ctl != null)
                {
                    var so = new SerializedObject(ctl);
                    var p = so.FindProperty("minutesPerDay");
                    if (p != null) p.floatValue = 12f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            EditorSceneManager.SaveScene(game, GameScene);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TitleScene, true),
                new EditorBuildSettingsScene(GameScene, true)
            };
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Ben 10 Alien Genesis";
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "Fan Project";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        [MenuItem("Ben10/Configurar Android (ARM64 + IL2CPP)", priority = 20)]
        public static void ConfigureAndroid()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.fanproject.aliengenesis");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            ConfigurePlayer();
            Debug.Log("[Ben10] Android configurado. Usa File > Build Profiles / Build Settings > Build.");
        }



        /// <summary>
        /// Unity Build Automation (Cloud Build): en las opciones avanzadas del target pon
        /// "Pre-export method name" = AlienGenesis.EditorTools.Ben10Builder.PreExport
        /// Prepara el proyecto (materiales, URP, agua, escenas) justo antes de exportar el APK.
        /// </summary>
        public static void PreExport()
        {
            BuildAll(false);
            if (buildFailed || !File.Exists(TitleScene) || !File.Exists(GameScene))
                throw new Exception("[Ben10] No se pudo preparar el proyecto (mira los errores de arriba).");
            ConfigureAndroid();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ben10] PreExport listo: escenas Title y Game en Build Settings.");
        }

        /// <summary>
        /// Compilacion automatica (GitHub Actions / linea de comandos):
        /// Unity -batchmode -executeMethod AlienGenesis.EditorTools.Ben10Builder.BuildAndroidCI -customBuildPath build/Android
        /// </summary>
        public static void BuildAndroidCI()
        {
            try
            {
                BuildAll(false);
                if (buildFailed || !File.Exists(TitleScene) || !File.Exists(GameScene))
                    throw new Exception("No se pudo preparar el proyecto (revisa los errores de arriba).");
                ConfigureAndroid();
                string path = "build/Android/Ben10AlienGenesis.apk";
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-customBuildPath") path = args[i + 1];
                if (string.IsNullOrEmpty(Path.GetExtension(path))) path = Path.Combine(path, "Ben10AlienGenesis.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                EditorUserBuildSettings.buildAppBundle = false;
                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { TitleScene, GameScene },
                    locationPathName = path,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                };
                var report = BuildPipeline.BuildPlayer(opts);
                Debug.Log("[Ben10] Resultado de la compilacion: " + report.summary.result + " -> " + path);
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
            }
            catch (Exception e)
            {
                Debug.LogError("[Ben10] BuildAndroidCI fallo: " + e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Ben10/Abrir escena Titulo", priority = 10)]
        public static void OpenTitle() { EditorSceneManager.OpenScene(TitleScene); }

        [MenuItem("Ben10/Abrir escena Juego", priority = 11)]
        public static void OpenGame() { EditorSceneManager.OpenScene(GameScene); }
    }
}

