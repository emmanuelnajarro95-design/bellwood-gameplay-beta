using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace SkyWeather
{
    /// <summary>Biome of a weather zone: decides which kinds of weather are possible and how often.</summary>
    public enum WeatherBiome
    {
        Meadow,
        Forest,
        Mountains,
        Coast
    }

    /// <summary>Weather zone defined in the Inspector.</summary>
    [Serializable]
    public sealed class InspectorZone
    {
        [Tooltip("Zone identifier (the one you pass to CurrentWeather.EnterZone).")]
        public string id = "zone";
        [FormerlySerializedAs("bioma")]
        public WeatherBiome biome = WeatherBiome.Meadow;
        [Tooltip("Other world zones (villages, interiors) that share the sky of this one.")]
        [FormerlySerializedAs("alias")]
        public string[] aliases = Array.Empty<string>();
    }

    /// <summary>
    /// Sky controller: skybox, sun and moon, directional light, ambient light (Trilight) and fog driven by the time of
    /// day and the weather. Put it in the scene (Tools > Sky &amp; Weather > Create Sky in Scene). When disabled it puts
    /// the scene back the way it was.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    [AddComponentMenu("Sky and Weather/Sky Controller")]
    public sealed class SkyController : MonoBehaviour
    {
        public static SkyController Instance { get; private set; }

        [Header("Resources")]
        [Tooltip("SkyWeather/Sky shader. Assigned automatically when the sky is created from the menu.")]
        [FormerlySerializedAs("shaderCielo")]
        [SerializeField] private Shader skyShader;
        [Tooltip("Particle material for rain and snow (Materials/WeatherParticle).")]
        [FormerlySerializedAs("materialParticulas")]
        [SerializeField] private Material particleMaterial;
        [Tooltip("Directional light used as sun and moon. Empty = the scene's sun or the first directional light.")]
        [FormerlySerializedAs("luzDireccional")]
        [SerializeField] private Light directionalLight;

        [Header("Clock and Weather")]
        [Tooltip("Real minutes that a full game day lasts.")]
        [Min(0.1f)]
        [FormerlySerializedAs("minutosPorDia")]
        [SerializeField] private float minutesPerDay = 10f;
        [Tooltip("How many real minutes pass between possible weather changes.")]
        [Min(0.1f)]
        [FormerlySerializedAs("minutosPorTramoClima")]
        [SerializeField] private float minutesPerWeatherSlot = 5f;
        [Tooltip("Seconds that the transition between two kinds of weather lasts.")]
        [Min(0f)]
        [FormerlySerializedAs("segundosTransicion")]
        [SerializeField] private float transitionSeconds = 30f;
        [Tooltip("Weather seed. The same seed on every machine gives the same weather.")]
        [FormerlySerializedAs("semilla")]
        [SerializeField] private int seed = WeatherEngine.DefaultSeed;
        [Tooltip("Hour at which the game starts (0..24). Negative = the hour of the UTC clock, the same for every player.")]
        [Range(-1f, 24f)]
        [FormerlySerializedAs("horaInicial")]
        [SerializeField] private float startHour = -1f;
        [Tooltip("Biome of the global zone (the one used outside any zone).")]
        [FormerlySerializedAs("biomaGeneral")]
        [SerializeField] private WeatherBiome globalBiome = WeatherBiome.Meadow;
        [FormerlySerializedAs("zonas")]
        [SerializeField] private List<InspectorZone> zones = new List<InspectorZone>();

        [Header("Scene")]
        [Tooltip("Virtual latitude for the arc of the sun and the moon.")]
        [Range(0f, 80f)]
        [FormerlySerializedAs("latitud")]
        [SerializeField] private float latitude = 35f;
        [Tooltip("Multiplier of the directional light intensity.")]
        [Range(0.1f, 3f)]
        [FormerlySerializedAs("escalaIntensidadLuz")]
        [SerializeField] private float lightIntensityScale = 1f;
        [FormerlySerializedAs("controlarNiebla")]
        [SerializeField] private bool controlFog = true;
        [Tooltip("Minimum fog density (raise it on mobile or VR to hide the edge of the far clip plane).")]
        [Range(0f, 0.05f)]
        [FormerlySerializedAs("nieblaMinima")]
        [SerializeField] private float minFogDensity;
        [FormerlySerializedAs("controlarLuzAmbiente")]
        [SerializeField] private bool controlAmbientLight = true;
        [Tooltip("Keeps the sky when the scene changes.")]
        [FormerlySerializedAs("persistirEntreEscenas")]
        [SerializeField] private bool persistAcrossScenes;

        [Header("Quality")]
        [Tooltip("Picks the effects budget from the platform automatically (PC, PC with headset, standalone headset, mobile).")]
        [FormerlySerializedAs("detectarGama")]
        [SerializeField] private bool detectTier = true;
        [FormerlySerializedAs("gama")]
        [SerializeField] private WeatherTier tier = WeatherTier.Pc;

        private Material skyboxMaterial;
        private bool ownsLight;
        private Vector2 cloudOffset;
        private float atmosphereTimer;
        private const float AtmosphereInterval = 0.10f; // 10 Hz

        private SunCycleState sunState;
        private WeatherBlendState blendState;
        private AtmosphereState atmosphereState;
        private WeatherBudget budget;

        private SceneBackup backup;

        private static readonly int PropZenithColor = Shader.PropertyToID("_ZenithColor");
        private static readonly int PropHorizonColor = Shader.PropertyToID("_HorizonColor");
        private static readonly int PropGroundColor = Shader.PropertyToID("_SkyGroundColor");
        private static readonly int PropSunDirection = Shader.PropertyToID("_SunDirection");
        private static readonly int PropMoonDirection = Shader.PropertyToID("_MoonDirection");
        private static readonly int PropNightFactor = Shader.PropertyToID("_NightFactor");
        private static readonly int PropCloudCoverage = Shader.PropertyToID("_CloudCoverage");
        private static readonly int PropCloudsEnabled = Shader.PropertyToID("_CloudsEnabled");
        private static readonly int PropWindOffset = Shader.PropertyToID("_WindOffset");
        private static readonly int PropLightningFlash = Shader.PropertyToID("_LightningFlash");
        private static readonly int PropFogColor = Shader.PropertyToID("_SkyFogColor");
        private static readonly int PropSkyFog = Shader.PropertyToID("_SkyFogBlend");

        public SunCycleState SunState => sunState;
        public WeatherBlendState BlendState => blendState;
        public AtmosphereState AtmosphereState => atmosphereState;
        public WeatherBudget Budget => budget;
        public WeatherTier Tier => tier;
        public Material SkyboxMaterial => skyboxMaterial;
        public Material ParticleMaterial => particleMaterial;
        public Light DirectionalLight => directionalLight;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[Sky & Weather] There is already an active SkyController; destroying the duplicate.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (persistAcrossScenes && transform.parent == null) DontDestroyOnLoad(gameObject);

            ApplyRules();
            if (startHour >= 0f && CurrentWeather.Source is EngineWeatherSource local) local.GoToHour(startHour);
            UpdateTier();
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            if (Instance != this) return;

            backup = SceneBackup.Capture();
            CreateMaterial();
            FindLight();
            HookSceneManager(true);
            RefreshNow();
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            HookSceneManager(false);
            backup?.Restore(ownsLight ? null : directionalLight);
            backup = null;
        }

        private void OnDestroy()
        {
            if (skyboxMaterial != null) Destroy(skyboxMaterial);
            if (ownsLight && directionalLight != null) Destroy(directionalLight.gameObject);
            if (Instance == this) Instance = null;
        }

        /// <summary>Passes the Inspector values to the clock rules and to the engine.</summary>
        public void ApplyRules()
        {
            WeatherRules.RealMinutesPerDay = minutesPerDay;
            WeatherRules.MinutesPerWeatherSlot = minutesPerWeatherSlot;
            WeatherRules.TransitionSeconds = transitionSeconds;
            WeatherEngine.Seed = seed;

            WeatherEngine.ClearZones();
            WeatherEngine.RegisterZone(WeatherRules.GlobalZone, globalBiome.ToString());
            foreach (var zone in zones)
            {
                if (zone == null || string.IsNullOrEmpty(zone.id)) continue;
                WeatherEngine.RegisterZone(zone.id, zone.biome.ToString());
                if (zone.aliases == null) continue;
                foreach (var other in zone.aliases) WeatherEngine.RegisterAlias(other, zone.id);
            }
        }

        private void UpdateTier()
        {
            if (detectTier) tier = Conversion.DetectTier();
            budget = WeatherBudget.Get(tier);
        }

        private void CreateMaterial()
        {
            if (skyboxMaterial != null)
            {
                RenderSettings.skybox = skyboxMaterial;
                return;
            }
#if UNITY_EDITOR
            if (skyShader == null) skyShader = Shader.Find("SkyWeather/Sky");
#endif
            if (skyShader == null)
            {
                Debug.LogWarning("[Sky & Weather] The SkyController is missing the SkyWeather/Sky shader: the skybox will not change.", this);
                return;
            }
            skyboxMaterial = new Material(skyShader) { name = "SkyWeather (instance)", hideFlags = HideFlags.DontSave };
            RenderSettings.skybox = skyboxMaterial;
        }

        private void FindLight()
        {
            if (directionalLight == null) directionalLight = RenderSettings.sun;
            if (directionalLight == null)
            {
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i].type != LightType.Directional) continue;
                    directionalLight = lights[i];
                    break;
                }
            }
            if (directionalLight == null)
            {
                var go = new GameObject("Sun (Sky & Weather)");
                go.transform.SetParent(transform, false);
                directionalLight = go.AddComponent<Light>();
                directionalLight.type = LightType.Directional;
                directionalLight.shadows = LightShadows.Soft;
                ownsLight = true;
            }
            RenderSettings.sun = directionalLight;
        }

        // RenderSettings belong to the active scene: when it changes (for example when another one is loaded additively) they are reasserted.
        private void HookSceneManager(bool hook)
        {
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            if (hook) UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private void OnActiveSceneChanged(UnityEngine.SceneManagement.Scene previous, UnityEngine.SceneManagement.Scene next)
        {
            ReassertScene();
            RefreshNow();
        }

        private void ReassertScene()
        {
            if (skyboxMaterial != null && RenderSettings.skybox != skyboxMaterial) RenderSettings.skybox = skyboxMaterial;
            if (directionalLight == null || !directionalLight.isActiveAndEnabled)
            {
                if (ownsLight && directionalLight != null) Destroy(directionalLight.gameObject);
                ownsLight = false;
                directionalLight = null;
                FindLight();
            }
            if (RenderSettings.sun != directionalLight) RenderSettings.sun = directionalLight;
        }

        private void Update()
        {
            sunState = SunCycle.Evaluate(CurrentWeather.CurrentHour, latitude);
            UpdateLightRotation();

            // The clouds drift with the wind.
            Vector3 wind = WeatherWind.Vector;
            float dt = Time.deltaTime;
            cloudOffset.x += wind.x * dt * 0.003f;
            cloudOffset.y += wind.z * dt * 0.003f;
            if (skyboxMaterial != null)
                skyboxMaterial.SetVector(PropWindOffset, new Vector4(cloudOffset.x, 0f, cloudOffset.y, 0f));

            atmosphereTimer += Time.unscaledDeltaTime;
            if (atmosphereTimer >= AtmosphereInterval)
            {
                atmosphereTimer = 0f;
                ReassertScene();
                if (detectTier) UpdateTier(); // the platform can turn XR on or off at runtime
                UpdateAtmosphere();
            }
        }

        private void UpdateLightRotation()
        {
            if (directionalLight == null) return;
            // By day the light comes from the sun; at night, from the moon.
            bool useSun = sunState.SunElevation >= -2f;
            Vector3 bodyDirection = useSun
                ? new Vector3(sunState.SunDirX, sunState.SunDirY, sunState.SunDirZ)
                : new Vector3(sunState.MoonDirX, sunState.MoonDirY, sunState.MoonDirZ);
            if (bodyDirection.sqrMagnitude > 1e-4f) directionalLight.transform.forward = -bodyDirection.normalized;
        }

        /// <summary>Recomputes everything right now (useful after changing the hour or the weather by hand).</summary>
        public void RefreshNow()
        {
            sunState = SunCycle.Evaluate(CurrentWeather.CurrentHour, latitude);
            UpdateLightRotation();
            UpdateAtmosphere();
        }

        private void UpdateAtmosphere()
        {
            WeatherState weather = CurrentWeather.State();
            blendState = WeatherBlend.Calculate(
                weather.Type, weather.Intensity,
                weather.Next, weather.NextIntensity,
                weather.ChangeAtMs, CurrentWeather.NowMs,
                (float)WeatherRules.TransitionSeconds);
            atmosphereState = AtmosphereProfile.Evaluate(sunState, blendState);

            if (controlAmbientLight)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Conversion.ToColor(atmosphereState.AmbientSky);
                RenderSettings.ambientEquatorColor = Conversion.ToColor(atmosphereState.AmbientEquator);
                RenderSettings.ambientGroundColor = Conversion.ToColor(atmosphereState.AmbientGround);
            }

            if (controlFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Conversion.ToColor(atmosphereState.FogColor);
                RenderSettings.fogDensity = Mathf.Max(atmosphereState.FogDensity, minFogDensity);
            }

            if (directionalLight != null)
            {
                directionalLight.color = Conversion.ToColor(atmosphereState.MainLightColor);
                directionalLight.intensity = atmosphereState.MainLightIntensity * lightIntensityScale;
            }

            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetColor(PropZenithColor, Conversion.ToColor(atmosphereState.ZenithColor));
                skyboxMaterial.SetColor(PropHorizonColor, Conversion.ToColor(atmosphereState.HorizonColor));
                skyboxMaterial.SetColor(PropGroundColor, Conversion.ToColor(atmosphereState.SkyGroundColor));
                skyboxMaterial.SetVector(PropSunDirection, new Vector4(sunState.SunDirX, sunState.SunDirY, sunState.SunDirZ, 0f));
                skyboxMaterial.SetVector(PropMoonDirection, new Vector4(sunState.MoonDirX, sunState.MoonDirY, sunState.MoonDirZ, 0f));
                skyboxMaterial.SetFloat(PropNightFactor, sunState.NightFactor);
                skyboxMaterial.SetFloat(PropCloudCoverage, atmosphereState.CloudCoverage);
                skyboxMaterial.SetFloat(PropCloudsEnabled, budget.ShaderClouds ? 1f : 0f);
                skyboxMaterial.SetColor(PropFogColor, Conversion.ToColor(atmosphereState.FogColor));
                skyboxMaterial.SetFloat(PropSkyFog, SkyFog(atmosphereState.FogDensity));
            }
        }

        /// <summary>How much the skybox horizon blends into the fog (0 with the base fog, ~0.7 with dense fog).</summary>
        public static float SkyFog(float fogDensity) => Mathf.Clamp01((fogDensity - 0.001f) * 80f);

        /// <summary>Lightning flash in the sky and in the light (used by Storm).</summary>
        public void TriggerLightningFlash(float intensity)
        {
            if (skyboxMaterial != null) skyboxMaterial.SetFloat(PropLightningFlash, intensity);
            if (directionalLight != null) directionalLight.intensity += intensity * 2.5f;
        }

        public void ClearLightningFlash()
        {
            if (skyboxMaterial != null) skyboxMaterial.SetFloat(PropLightningFlash, 0f);
        }

#if UNITY_EDITOR
        /// <summary>Called by the editor menu to assign the package's shader and material.</summary>
        public void AssignResources(Shader shader, Material particles)
        {
            skyShader = shader;
            particleMaterial = particles;
        }

        private void OnValidate()
        {
            if (Application.isPlaying && Instance == this)
            {
                ApplyRules();
                UpdateTier();
            }
        }
#endif

        /// <summary>Copy of what the sky touches in the scene, to give it back when disabled.</summary>
        private sealed class SceneBackup
        {
            private Material skybox;
            private AmbientMode ambientMode;
            private Color ambientSky, ambientEquator, ambientGround;
            private bool fog;
            private FogMode fogMode;
            private Color fogColor;
            private float fogDensity;
            private Light sun;
            private Color sunColor;
            private float sunIntensity;
            private Quaternion sunRotation;

            public static SceneBackup Capture()
            {
                var b = new SceneBackup
                {
                    skybox = RenderSettings.skybox,
                    ambientMode = RenderSettings.ambientMode,
                    ambientSky = RenderSettings.ambientSkyColor,
                    ambientEquator = RenderSettings.ambientEquatorColor,
                    ambientGround = RenderSettings.ambientGroundColor,
                    fog = RenderSettings.fog,
                    fogMode = RenderSettings.fogMode,
                    fogColor = RenderSettings.fogColor,
                    fogDensity = RenderSettings.fogDensity,
                    sun = RenderSettings.sun,
                };
                if (b.sun != null)
                {
                    b.sunColor = b.sun.color;
                    b.sunIntensity = b.sun.intensity;
                    b.sunRotation = b.sun.transform.rotation;
                }
                return b;
            }

            public void Restore(Light usedLight)
            {
                RenderSettings.skybox = skybox;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientSkyColor = ambientSky;
                RenderSettings.ambientEquatorColor = ambientEquator;
                RenderSettings.ambientGroundColor = ambientGround;
                RenderSettings.fog = fog;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = fogDensity;
                RenderSettings.sun = sun;
                // The light is only restored if it is the same one that was captured (a light the sky created is destroyed separately).
                if (sun != null && sun == usedLight)
                {
                    sun.color = sunColor;
                    sun.intensity = sunIntensity;
                    sun.transform.rotation = sunRotation;
                }
            }
        }
    }
}
