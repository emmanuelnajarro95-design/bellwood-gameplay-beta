#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

[InitializeOnLoad]
public static class BuildBetaScene
{
    private const string ScenePath = "Assets/BellwoodBeta/Scenes/BellwoodGameplayBeta.unity";

    static BuildBetaScene()
    {
        EditorApplication.delayCall += TryCreateFirstScene;
    }

    private static void TryCreateFirstScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        RobotAssetBootstrap.EnsureAssets();
        if (!File.Exists(ScenePath))
            CreateOrRebuildScene();
    }

    [MenuItem("Bellwood Beta/Create or Rebuild Gameplay Scene")]
    public static void CreateOrRebuildScene()
    {
        RobotAssetBootstrap.EnsureAssets();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material grass = MakeMaterial("GALVAN - dark holographic grid floor", new Color(0.012f, 0.045f, 0.038f));
        Material trim = MakeGlowMaterial("GALVAN - perimeter energy lines", new Color(0.04f, 0.85f, 0.22f));

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Large flat sci-fi test ground";
        ground.transform.position = new Vector3(0f, -0.25f, 0f);
        ground.transform.localScale = new Vector3(120f, 0.5f, 120f);
        ground.GetComponent<Renderer>().sharedMaterial = grass;

        // The arena remains flat; only the boundary receives a restrained green holographic accent.
        CreateMarker("North energy boundary", new Vector3(0f, 0.015f, 55f), new Vector3(110f, 0.03f, 0.35f), trim);
        CreateMarker("South energy boundary", new Vector3(0f, 0.015f, -55f), new Vector3(110f, 0.03f, 0.35f), trim);
        CreateMarker("East energy boundary", new Vector3(55f, 0.015f, 0f), new Vector3(0.35f, 0.03f, 110f), trim);
        CreateMarker("West energy boundary", new Vector3(-55f, 0.015f, 0f), new Vector3(0.35f, 0.03f, 110f), trim);

        GameObject player = new GameObject("Player - GALVAN Robot");
        player.transform.position = new Vector3(0f, 0.02f, 0f);
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.85f;
        cc.radius = 0.29f;
        cc.center = new Vector3(0f, 0.94f, 0f);
        cc.stepOffset = 0.32f;
        cc.slopeLimit = 48f;

        HeroAnimationController anim;
        Transform visualRoot;
        GameObject robotPrefab = RobotAssetBootstrap.LoadRobotPrefab();

        if (robotPrefab != null)
        {
            GameObject robot = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab);
            robot.name = "GALVAN - CC0 Humanoid Robot";
            robot.transform.SetParent(player.transform, false);
            robot.transform.localPosition = Vector3.zero;
            robot.transform.localRotation = Quaternion.identity;
            robot.transform.localScale = Vector3.one;

            Material robotMaterial = RobotAssetBootstrap.LoadRobotMaterial();
            if (robotMaterial != null)
            {
                foreach (Renderer renderer in robot.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = robotMaterial;
                    renderer.sharedMaterials = materials;
                }
            }

            Animation importedAnimation = robot.GetComponent<Animation>();
            if (importedAnimation == null)
                importedAnimation = robot.AddComponent<Animation>();
            RobotAssetBootstrap.ConfigureLegacyAnimations(importedAnimation);

            anim = player.AddComponent<HeroAnimationController>();
            anim.Configure(importedAnimation);
            OmnitrixCorePop.AttachToRobot(robot.transform);
            visualRoot = robot.transform;
        }
        else
        {
            Debug.LogWarning("GALVAN robot FBX was not available; using the fallback test character.");
            anim = ProceduralHeroBuilder.Build(player.transform);
            HeroAnimationAssetBuilder.Configure(player);
            visualRoot = player.transform.Find("BodyPivot");
        }

        ThirdPersonController mover = player.AddComponent<ThirdPersonController>();
        mover.SetAnimationReference(anim);

        OmnitrixDial dial = player.AddComponent<OmnitrixDial>();
        dial.Configure(visualRoot, anim);

        GameObject cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        Camera cam = cameraGo.AddComponent<Camera>();
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.08f;
        cam.allowHDR = true;
        cam.backgroundColor = new Color(0.018f, 0.035f, 0.045f);
        cameraGo.AddComponent<AudioListener>();
        ThirdPersonCamera orbit = cameraGo.AddComponent<ThirdPersonCamera>();
        orbit.SetTarget(player.transform);
        mover.SetCamera(cameraGo.transform);

        GameObject lightGo = new GameObject("Sun - Soft Cinematic Daylight");
        Light sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.18f;
        sun.color = new Color(0.82f, 0.94f, 0.88f);
        lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        RenderSettings.ambientLight = new Color(0.24f, 0.34f, 0.31f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.018f, 0.055f, 0.05f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0032f;

        GameObject ui = new GameObject("Gameplay HUD");
        ui.AddComponent<BetaHUD>();
        ui.AddComponent<MainMenuOverlay>();

        GameObject mobileControls = new GameObject("Mobile Controls");
        mobileControls.AddComponent<MobileControls>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Selection.activeGameObject = player;
        Debug.Log("GALVAN Android test scene created with the imported humanoid robot, animated Omnitrix core and mobile sci-fi floor shader.");
    }

    private static void CreateMarker(string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = name;
        marker.transform.position = position;
        marker.transform.localScale = scale;
        marker.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(marker.GetComponent<Collider>());
    }

    private static Material MakeMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("GALVAN/TechGround");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_LineColor")) mat.SetColor("_LineColor", new Color(0.02f, 0.34f, 0.13f));
        if (mat.HasProperty("_GridScale")) mat.SetFloat("_GridScale", 0.16f);
        return mat;
    }

    private static Material MakeGlowMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_Color")) mat.color = color;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2.2f);
        }
        return mat;
    }
}
#endif
