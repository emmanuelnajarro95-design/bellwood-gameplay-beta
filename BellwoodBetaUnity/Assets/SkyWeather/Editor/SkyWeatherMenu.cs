using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyWeather.Editor
{
    /// <summary>Package menus: create the sky in the scene and a demo scene.</summary>
    public static class SkyWeatherMenu
    {
        private const string ShaderName = "SkyWeather/Sky";

        [MenuItem("Tools/Sky and Weather/Create Sky in Scene", priority = 0)]
        [MenuItem("GameObject/Sky and Weather/Sky and Weather", priority = 10)]
        public static void CreateSky()
        {
            var existing = Object.FindFirstObjectByType<SkyController>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing);
                Debug.Log("[Sky & Weather] The scene already has a sky: it was selected.");
                return;
            }
            var go = CreateSkyObject();
            Selection.activeGameObject = go;
        }

        /// <summary>Creates the object with every component and the package resources assigned.</summary>
        public static GameObject CreateSkyObject()
        {
            var go = new GameObject("Sky & Weather");
            Undo.RegisterCreatedObjectUndo(go, "Create Sky & Weather");
            var sky = go.AddComponent<SkyController>();
            sky.AssignResources(Shader.Find(ShaderName), FindParticleMaterial());
            go.AddComponent<Precipitation>();
            go.AddComponent<Storm>();
            go.AddComponent<WeatherWind>();
            go.AddComponent<RainRipples>();
            EditorUtility.SetDirty(sky);
            EditorSceneManager.MarkSceneDirty(go.scene);
            return go;
        }

        [MenuItem("Tools/Sky and Weather/Create Demo Scene", priority = 20)]
        public static void CreateDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.farClipPlane = 1500f;
            cameraGo.transform.SetPositionAndRotation(new Vector3(0f, 4f, -18f), Quaternion.Euler(8f, 0f, 0f));

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            CreatePrimitive(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(30f, 1f, 30f), new Color(0.32f, 0.45f, 0.27f));
            CreatePrimitive(PrimitiveType.Cube, "House", new Vector3(-6f, 1.5f, 4f), new Vector3(5f, 3f, 5f), new Color(0.72f, 0.62f, 0.5f));
            CreatePrimitive(PrimitiveType.Cube, "Roof (no rain under it)", new Vector3(5f, 3.2f, 0f), new Vector3(6f, 0.3f, 6f), new Color(0.45f, 0.3f, 0.25f));
            for (int i = 0; i < 4; i++)
            {
                float x = 5f + (i % 2 == 0 ? -2.6f : 2.6f);
                float z = i < 2 ? -2.6f : 2.6f;
                CreatePrimitive(PrimitiveType.Cylinder, "Post", new Vector3(x, 1.5f, z), new Vector3(0.25f, 1.5f, 0.25f), new Color(0.4f, 0.28f, 0.2f));
            }
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                var position = new Vector3(Mathf.Cos(angle) * 22f, 2.5f, Mathf.Sin(angle) * 22f + 10f);
                CreatePrimitive(PrimitiveType.Capsule, "Tree", position, new Vector3(2f, 2.5f, 2f), new Color(0.18f, 0.36f, 0.2f));
            }

            var sky = CreateSkyObject();
            sky.AddComponent<WeatherPanel>();
            Selection.activeGameObject = sky;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Sky & Weather] Demo scene created. Enter Play mode and use the panel to change the hour and the weather.");
        }

        private static void CreatePrimitive(PrimitiveType type, string objectName, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = objectName;
            go.transform.position = position;
            go.transform.localScale = scale;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return;
            var material = new Material(shader) { name = objectName };
            material.SetColor("_BaseColor", color);
            material.color = color;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>Particle material of the package (looks next to the package scripts first).</summary>
        public static Material FindParticleMaterial()
        {
            string folder = PackageFolder();
            if (!string.IsNullOrEmpty(folder))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Runtime/Materials/WeatherParticle.mat");
                if (material != null) return material;
            }
            foreach (string guid in AssetDatabase.FindAssets("WeatherParticle t:Material"))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material != null) return material;
            }
            Debug.LogWarning("[Sky & Weather] Materials/WeatherParticle.mat was not found: assign it by hand on the SkyController.");
            return null;
        }

        /// <summary>Root folder of the package (Assets/... or Packages/...), deduced from the location of this script.</summary>
        public static string PackageFolder()
        {
            var guids = AssetDatabase.FindAssets("SkyWeatherMenu t:MonoScript");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                int cut = path.LastIndexOf("/Editor/");
                if (cut > 0) return path.Substring(0, cut);
            }
            return null;
        }
    }
}
