using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyWeather.Editor
{
    /// <summary>In-scene preview: hour, weather and latitude without entering Play mode. "Restore" puts the scene back the way it was.</summary>
    public sealed class SkyWeatherWindow : EditorWindow
    {
        private float hour = 12f;
        private WeatherType weather = WeatherType.Clear;
        private float intensity = 1f;
        private float latitude = 35f;

        private bool backedUp;
        private Material originalSkybox;
        private AmbientMode originalAmbientMode;
        private Color ambientSky, ambientEquator, ambientGround;
        private bool originalFog;
        private FogMode originalFogMode;
        private Color originalFogColor;
        private float originalFogDensity;
        private Light originalSun;
        private Color originalSunColor;
        private float originalSunIntensity;
        private Quaternion originalSunRotation;

        private Material temporaryMaterial;

        /// <summary>Previewed game hour (0..24).</summary>
        public float Hour => hour;

        /// <summary>Previewed weather.</summary>
        public WeatherType Weather => weather;

        /// <summary>Previewed weather intensity (0..1).</summary>
        public float Intensity => intensity;

        /// <summary>Previewed latitude in degrees.</summary>
        public float Latitude => latitude;

        /// <summary>True while the preview is applied to the scene (until "Restore").</summary>
        public bool IsPreviewApplied => backedUp;

        [MenuItem("Tools/Sky and Weather/Sky Preview", priority = 1)]
        [MenuItem("Window/Sky and Weather", priority = 2101)]
        public static void Open()
        {
            var window = GetWindow<SkyWeatherWindow>("Sky & Weather");
            window.minSize = new Vector2(360f, 380f);
            window.Show();
        }

        /// <summary>Sets the preview values and applies them to the scene (same as moving the controls). Ignored in Play mode.</summary>
        public void Preview(float previewHour, WeatherType previewWeather, float previewIntensity, float previewLatitude)
        {
            if (Application.isPlaying) return;
            hour = Mathf.Clamp(previewHour, 0f, 24f);
            weather = previewWeather;
            intensity = Mathf.Clamp01(previewIntensity);
            latitude = Mathf.Clamp(previewLatitude, 0f, 80f);
            Apply();
            Repaint();
        }

        private void OnEnable()
        {
            // The title is set here too: a window restored from a saved layout keeps the title it had then (even the old Spanish name).
            titleContent = new GUIContent("Sky & Weather");
        }

        private void OnDisable()
        {
            if (temporaryMaterial != null) DestroyImmediate(temporaryMaterial);
            temporaryMaterial = null;
        }

        private void BackUp()
        {
            if (backedUp) return;
            originalSkybox = RenderSettings.skybox;
            originalAmbientMode = RenderSettings.ambientMode;
            ambientSky = RenderSettings.ambientSkyColor;
            ambientEquator = RenderSettings.ambientEquatorColor;
            ambientGround = RenderSettings.ambientGroundColor;
            originalFog = RenderSettings.fog;
            originalFogMode = RenderSettings.fogMode;
            originalFogColor = RenderSettings.fogColor;
            originalFogDensity = RenderSettings.fogDensity;
            originalSun = RenderSettings.sun;
            if (originalSun == null)
            {
                foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light.type == LightType.Directional) { originalSun = light; break; }
            }
            if (originalSun != null)
            {
                originalSunColor = originalSun.color;
                originalSunIntensity = originalSun.intensity;
                originalSunRotation = originalSun.transform.rotation;
            }
            backedUp = true;
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Sky & Weather Preview", EditorStyles.boldLabel);
            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("In Play mode the SkyController drives the sky; use the Test Panel or CurrentWeather.", MessageType.Info);
                return;
            }
            EditorGUILayout.HelpBox("Try the hour and the weather in the scene without entering Play mode. \"Restore\" gives back the light, the fog and the skybox.", MessageType.Info);

            EditorGUI.BeginChangeCheck();
            hour = EditorGUILayout.Slider(new GUIContent("Hour", "Game hour between 0 and 24."), hour, 0f, 24f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("06:00")) hour = 6f;
            if (GUILayout.Button("12:00")) hour = 12f;
            if (GUILayout.Button("18:30")) hour = 18.5f;
            if (GUILayout.Button("00:00")) hour = 0f;
            EditorGUILayout.EndHorizontal();
            weather = (WeatherType)EditorGUILayout.EnumPopup("Weather", weather);
            intensity = EditorGUILayout.Slider("Intensity", intensity, 0f, 1f);
            latitude = EditorGUILayout.Slider(new GUIContent("Latitude", "Tilt of the sun's arc, in degrees."), latitude, 0f, 80f);
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.Space(8f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply", GUILayout.Height(28f)) || changed) Apply();
            if (GUILayout.Button("Restore", GUILayout.Height(28f))) Restore();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8f);
            if (GUILayout.Button("Create Sky in Scene")) SkyWeatherMenu.CreateSky();
            EditorGUILayout.LabelField($"{FormatHour(hour)} · {weather} ({intensity:P0})", EditorStyles.miniLabel);
        }

        private void Apply()
        {
            BackUp();
            var sun = SunCycle.Evaluate(hour, latitude);
            var blend = WeatherBlend.Calculate(weather, intensity, weather, intensity, 0, 1000, 90f);
            var atmosphere = AtmosphereProfile.Evaluate(sun, blend);

            if (temporaryMaterial == null)
            {
                var shader = Shader.Find("SkyWeather/Sky");
                if (shader != null) temporaryMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (temporaryMaterial != null)
            {
                temporaryMaterial.SetColor("_ZenithColor", Conversion.ToColor(atmosphere.ZenithColor));
                temporaryMaterial.SetColor("_HorizonColor", Conversion.ToColor(atmosphere.HorizonColor));
                temporaryMaterial.SetColor("_SkyGroundColor", Conversion.ToColor(atmosphere.SkyGroundColor));
                temporaryMaterial.SetVector("_SunDirection", new Vector4(sun.SunDirX, sun.SunDirY, sun.SunDirZ, 0f));
                temporaryMaterial.SetVector("_MoonDirection", new Vector4(sun.MoonDirX, sun.MoonDirY, sun.MoonDirZ, 0f));
                temporaryMaterial.SetFloat("_NightFactor", sun.NightFactor);
                temporaryMaterial.SetFloat("_CloudCoverage", atmosphere.CloudCoverage);
                temporaryMaterial.SetFloat("_CloudsEnabled", 1f);
                temporaryMaterial.SetColor("_SkyFogColor", Conversion.ToColor(atmosphere.FogColor));
                temporaryMaterial.SetFloat("_SkyFogBlend", SkyController.SkyFog(atmosphere.FogDensity));
                RenderSettings.skybox = temporaryMaterial;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Conversion.ToColor(atmosphere.AmbientSky);
            RenderSettings.ambientEquatorColor = Conversion.ToColor(atmosphere.AmbientEquator);
            RenderSettings.ambientGroundColor = Conversion.ToColor(atmosphere.AmbientGround);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Conversion.ToColor(atmosphere.FogColor);
            RenderSettings.fogDensity = atmosphere.FogDensity;

            var light = RenderSettings.sun != null ? RenderSettings.sun : originalSun;
            if (light != null)
            {
                light.color = Conversion.ToColor(atmosphere.MainLightColor);
                light.intensity = atmosphere.MainLightIntensity;
                bool useSun = sun.SunElevation >= -2f;
                Vector3 direction = useSun
                    ? new Vector3(sun.SunDirX, sun.SunDirY, sun.SunDirZ)
                    : new Vector3(sun.MoonDirX, sun.MoonDirY, sun.MoonDirZ);
                if (direction.sqrMagnitude > 1e-4f) light.transform.forward = -direction.normalized;
            }
            SceneView.RepaintAll();
        }

        private void Restore()
        {
            if (!backedUp) return;
            RenderSettings.skybox = originalSkybox;
            RenderSettings.ambientMode = originalAmbientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
            RenderSettings.fog = originalFog;
            RenderSettings.fogMode = originalFogMode;
            RenderSettings.fogColor = originalFogColor;
            RenderSettings.fogDensity = originalFogDensity;
            if (originalSun != null)
            {
                originalSun.color = originalSunColor;
                originalSun.intensity = originalSunIntensity;
                originalSun.transform.rotation = originalSunRotation;
            }
            backedUp = false;
            SceneView.RepaintAll();
        }

        private static string FormatHour(float h)
        {
            int total = (int)Math.Floor(h * 60f);
            return $"{(WorldClock.IsNight(h) ? "☾" : "☀")} {(total / 60) % 24:D2}:{total % 60:D2}";
        }
    }
}
