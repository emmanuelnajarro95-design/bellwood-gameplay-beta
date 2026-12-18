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
        if (!File.Exists(ScenePath))
            CreateOrRebuildScene();
    }

    [MenuItem("Bellwood Beta/Create or Rebuild Gameplay Scene")]
    public static void CreateOrRebuildScene()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material grass = MakeMaterial("Flat test area - grass", new Color(0.25f, 0.43f, 0.22f));
        Material trim = MakeMaterial("Test area border", new Color(0.16f, 0.29f, 0.15f));

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Large flat test ground";
        ground.transform.position = new Vector3(0f, -0.25f, 0f);
        ground.transform.localScale = new Vector3(120f, 0.5f, 120f);
        ground.GetComponent<Renderer>().sharedMaterial = grass;

        // Simple flat boundary markers; the playable area remains completely level.
        CreateMarker("North boundary", new Vector3(0f, 0.015f, 55f), new Vector3(110f, 0.03f, 0.35f), trim);
        CreateMarker("South boundary", new Vector3(0f, 0.015f, -55f), new Vector3(110f, 0.03f, 0.35f), trim);
        CreateMarker("East boundary", new Vector3(55f, 0.015f, 0f), new Vector3(0.35f, 0.03f, 110f), trim);
        CreateMarker("West boundary", new Vector3(-55f, 0.015f, 0f), new Vector3(0.35f, 0.03f, 110f), trim);

        GameObject player = new GameObject("Player - Human test character");
        player.transform.position = new Vector3(0f, 0.08f, 0f);
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.85f;
        cc.radius = 0.29f;
        cc.center = new Vector3(0f, 0.94f, 0f);
        cc.stepOffset = 0.32f;
        cc.slopeLimit = 48f;

        // Reuse the project's existing human character and animation rig.
        HeroAnimationController anim = ProceduralHeroBuilder.Build(player.transform);
        HeroAnimationAssetBuilder.Configure(player);

        ThirdPersonController mover = player.AddComponent<ThirdPersonController>();
        mover.SetAnimationReference(anim);

        OmnitrixDial dial = player.AddComponent<OmnitrixDial>();
        dial.Configure(player.transform.Find("BodyPivot"), anim);

        GameObject cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        Camera cam = cameraGo.AddComponent<Camera>();
        cam.fieldOfView = 64f;
        cam.nearClipPlane = 0.08f;
        cameraGo.AddComponent<AudioListener>();
        ThirdPersonCamera orbit = cameraGo.AddComponent<ThirdPersonCamera>();
        orbit.SetTarget(player.transform);
        mover.SetCamera(cameraGo.transform);

        GameObject lightGo = new GameObject("Sun - Soft Daylight");
        Light sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.2f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.58f, 0.62f, 0.58f);
        RenderSettings.fog = false;

        GameObject ui = new GameObject("Gameplay HUD");
        ui.AddComponent<BetaHUD>();
        ui.AddComponent<MainMenuOverlay>();

        GameObject mobileControls = new GameObject("Mobile Controls");
        mobileControls.AddComponent<MobileControls>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Selection.activeGameObject = player;
        Debug.Log("Flat human-character test scene created with the existing animation rig.");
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
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_Color")) mat.color = color;
        return mat;
    }
}
#endif
