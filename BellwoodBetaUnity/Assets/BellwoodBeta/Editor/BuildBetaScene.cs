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

        Material groundMat = MakeMaterial("Ground - warm asphalt", new Color(0.20f, 0.22f, 0.23f));
        Material sidewalkMat = MakeMaterial("Sidewalk", new Color(0.52f, 0.53f, 0.50f));
        Material buildingMat = MakeMaterial("Building concrete", new Color(0.55f, 0.59f, 0.61f));
        Material glassMat = MakeMaterial("Window glass", new Color(0.12f, 0.24f, 0.29f), true);
        Material greenMat = MakeMaterial("Accent green", new Color(0.08f, 0.42f, 0.16f));

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Test Block - Ground";
        ground.transform.position = new Vector3(0f, -0.25f, 0f);
        ground.transform.localScale = new Vector3(90f, 0.5f, 90f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        CreateRoad("Main road", new Vector3(0f, 0.015f, -9f), new Vector3(90f, 0.03f, 9f), groundMat);
        CreateRoad("Cross road", new Vector3(12f, 0.02f, 0f), new Vector3(9f, 0.04f, 90f), groundMat);
        CreateRoad("Sidewalk north", new Vector3(0f, 0.06f, -3.8f), new Vector3(90f, 0.12f, 1.4f), sidewalkMat);
        CreateRoad("Sidewalk south", new Vector3(0f, 0.06f, -14.2f), new Vector3(90f, 0.12f, 1.4f), sidewalkMat);
        CreateRoad("Sidewalk east", new Vector3(7.2f, 0.06f, 0f), new Vector3(1.4f, 0.12f, 90f), sidewalkMat);
        CreateRoad("Sidewalk west", new Vector3(16.8f, 0.06f, 0f), new Vector3(1.4f, 0.12f, 90f), sidewalkMat);
        CreateRoadMarkings();

        CreateBuilding("Corner shop - placeholder", new Vector3(-22f, 3f, -20f), new Vector3(12f, 6f, 10f), buildingMat, glassMat, greenMat);
        CreateBuilding("Apartment block - placeholder", new Vector3(28f, 6f, -22f), new Vector3(14f, 12f, 12f), buildingMat, glassMat, greenMat);
        CreateBuilding("Low office - placeholder", new Vector3(-25f, 4f, 21f), new Vector3(16f, 8f, 13f), buildingMat, glassMat, greenMat);
        CreateBuilding("Warehouse - placeholder", new Vector3(28f, 4f, 22f), new Vector3(18f, 8f, 15f), buildingMat, glassMat, greenMat);
        CreateStreetLights();
        CreateTrees();

        GameObject player = new GameObject("Player - Ben placeholder");
        player.transform.position = new Vector3(0f, 0.08f, 0f);
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.85f;
        cc.radius = 0.29f;
        cc.center = new Vector3(0f, 0.94f, 0f);
        cc.stepOffset = 0.32f;
        cc.slopeLimit = 48f;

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
        sun.intensity = 1.15f;
        lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        RenderSettings.ambientLight = new Color(0.52f, 0.56f, 0.60f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.65f, 0.72f, 0.78f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 130f;

        GameObject ui = new GameObject("Gameplay HUD");
        ui.AddComponent<BetaHUD>();
        ui.AddComponent<MainMenuOverlay>();

        GameObject mobileControls = new GameObject("Mobile Controls");
        mobileControls.AddComponent<MobileControls>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Selection.activeGameObject = player;
        Debug.Log("Bellwood gameplay beta scene created. Omnitrix dial is ready for alien prefabs.");
    }

    private static void CreateRoad(string name, Vector3 position, Vector3 scale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreateBuilding(string name, Vector3 position, Vector3 scale, Material wall, Material glass, Material accent)
    {
        GameObject building = new GameObject(name);
        building.transform.position = position;
        GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shell.name = "Building shell";
        shell.transform.SetParent(building.transform, false);
        shell.transform.localPosition = new Vector3(0f, scale.y * 0.5f, 0f);
        shell.transform.localScale = scale;
        shell.GetComponent<Renderer>().sharedMaterial = wall;

        int floors = Mathf.Max(1, Mathf.RoundToInt(scale.y / 3f));
        for (int floor = 0; floor < floors; floor++)
        {
            for (int window = -1; window <= 1; window++)
            {
                GameObject pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pane.name = "Window - placeholder";
                pane.transform.SetParent(building.transform, false);
                pane.transform.localPosition = new Vector3(window * scale.x * 0.26f, 1.55f + floor * 2.8f, -scale.z * 0.505f);
                pane.transform.localScale = new Vector3(Mathf.Min(1.8f, scale.x * 0.16f), 1.15f, 0.08f);
                pane.GetComponent<Renderer>().sharedMaterial = glass;
                Object.DestroyImmediate(pane.GetComponent<Collider>());
            }
        }

        GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sign.name = "Green sign band - placeholder";
        sign.transform.SetParent(building.transform, false);
        sign.transform.localPosition = new Vector3(0f, 1.05f, -scale.z * 0.51f);
        sign.transform.localScale = new Vector3(scale.x * 0.72f, 0.24f, 0.09f);
        sign.GetComponent<Renderer>().sharedMaterial = accent;
        Object.DestroyImmediate(sign.GetComponent<Collider>());
    }

    private static void CreateRoadMarkings()
    {
        Material white = MakeMaterial("Road marking white", new Color(0.88f, 0.88f, 0.82f));
        Material yellow = MakeMaterial("Road marking yellow", new Color(0.92f, 0.72f, 0.12f));
        for (int i = 0; i < 12; i++)
        {
            float z = -48f + i * 7.8f;
            CreateRoad("Main road dashed lane marking", new Vector3(-2.4f, 0.042f, z), new Vector3(0.16f, 0.018f, 3.6f), yellow);
        }
        for (int i = 0; i < 7; i++)
        {
            float x = 8.2f + i * 1.25f;
            CreateRoad("Crosswalk stripe", new Vector3(x, 0.052f, -9f), new Vector3(0.58f, 0.018f, 4.2f), white);
        }
        for (int i = 0; i < 5; i++)
        {
            float x = -32f + i * 16f;
            CreateRoad("Parking bay marking", new Vector3(x, 0.052f, -25.5f), new Vector3(0.12f, 0.018f, 5f), white);
        }
    }

    private static void CreateStreetLights()
    {
        Material metal = MakeMaterial("Street lamp metal", new Color(0.10f, 0.12f, 0.13f));
        Material lamp = MakeMaterial("Lamp glow", new Color(1f, 0.82f, 0.55f), true);
        for (int i = 0; i < 6; i++)
        {
            float z = -32f + i * 12f;
            CreatePart("Street lamp pole", new Vector3(-4.5f, 2.2f, z), new Vector3(0.12f, 4.4f, 0.12f), metal);
            CreatePart("Street lamp head", new Vector3(-4.5f, 4.4f, z + 0.65f), new Vector3(0.65f, 0.12f, 0.35f), lamp);
        }
    }

    private static void CreateTrees()
    {
        Material trunk = MakeMaterial("Tree trunk", new Color(0.25f, 0.16f, 0.09f));
        Material leaves = MakeMaterial("Tree leaves", new Color(0.12f, 0.32f, 0.14f));
        Vector3[] spots = { new Vector3(-38f, 0f, -30f), new Vector3(-38f, 0f, 22f), new Vector3(38f, 0f, -30f), new Vector3(39f, 0f, 30f), new Vector3(-7f, 0f, 34f) };
        foreach (Vector3 spot in spots)
        {
            CreatePart("Tree trunk", spot + Vector3.up * 1.3f, new Vector3(0.25f, 1.3f, 0.25f), trunk);
            CreatePart("Tree canopy", spot + Vector3.up * 3.25f, new Vector3(2.6f, 2.6f, 2.6f), leaves, PrimitiveType.Sphere);
        }
    }

    private static GameObject CreatePart(string name, Vector3 position, Vector3 scale, Material mat, PrimitiveType type = PrimitiveType.Cylinder)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.position = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = mat;
        return part;
    }

    private static Material MakeMaterial(string name, Color color, bool emission = false)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_Color")) mat.color = color;
        if (emission && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.25f);
        }
        return mat;
    }
}
#endif
