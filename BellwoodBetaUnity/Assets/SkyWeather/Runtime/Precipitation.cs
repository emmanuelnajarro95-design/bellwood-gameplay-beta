using UnityEngine;
using UnityEngine.Serialization;

namespace SkyWeather
{
    /// <summary>
    /// Rain, snow and splashes with particles that follow the camera. Nothing falls under a roof (upward raycast).
    /// The amount comes from the weather and from the budget of the hardware tier.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Sky and Weather/Precipitation")]
    public sealed class Precipitation : MonoBehaviour
    {
        [Tooltip("Camera that the rain follows. Empty = Camera.main.")]
        [FormerlySerializedAs("camara")]
        [SerializeField] private Camera targetCamera;
        [Tooltip("Particle material. Empty = the one on the SkyController.")]
        [SerializeField] private Material material;
        [Tooltip("Layers that count as a roof (no rain falls under them).")]
        [FormerlySerializedAs("capasTecho")]
        [SerializeField] private LayerMask roofLayers = ~0;
        [Tooltip("Maximum height above the camera at which a roof is searched for, in meters.")]
        [Min(1f)]
        [FormerlySerializedAs("alturaTecho")]
        [SerializeField] private float roofCheckHeight = 18f;
        [Tooltip("Height of the emitter box above the camera, in meters.")]
        [Min(2f)]
        [FormerlySerializedAs("alturaEmisor")]
        [SerializeField] private float emitterHeight = 14f;

        private ParticleSystem rainSystem;
        private ParticleSystem snowSystem;
        private ParticleSystem splashSystem;
        private Transform anchor;
        private bool underRoof;
        private bool hasGround;
        private float groundHeight;
        private float roofTimer;
        private const float RoofInterval = 0.25f;

        private SkyController sky;

        /// <summary>Whether the camera is under a roof (no rain falls on it).</summary>
        public bool UnderRoof => underRoof;

        private void Start()
        {
            sky = GetComponent<SkyController>();
            if (sky == null) sky = SkyController.Instance;
            Create();
        }

        private void OnDestroy()
        {
            if (anchor != null) Destroy(anchor.gameObject);
        }

        private void Create()
        {
            // The anchor lives at the scene root so that moving the camera does not move the rest of the sky.
            anchor = new GameObject("Precipitation (Sky & Weather)").transform;
            if (sky != null && sky.gameObject.scene.IsValid()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(anchor.gameObject, sky.gameObject.scene);

            rainSystem = CreateSystem("Rain", ConfigureRain);
            snowSystem = CreateSystem("Snow", ConfigureSnow);
            var budget = sky != null ? sky.Budget : WeatherBudget.Get(WeatherTier.Pc);
            if (budget.Splashes) splashSystem = CreateSystem("Splashes", ConfigureSplashes);

            if (material == null && sky != null) material = sky.ParticleMaterial;
            if (material == null)
            {
                Debug.LogWarning("[Sky & Weather] Precipitation has no material: assign Materials/WeatherParticle or the drops will look magenta.", this);
                return;
            }
            foreach (var ps in new[] { rainSystem, snowSystem, splashSystem })
                if (ps != null) ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        private ParticleSystem CreateSystem(string systemName, System.Action<ParticleSystem> configure)
        {
            var go = new GameObject(systemName);
            go.transform.SetParent(anchor, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            configure(ps);
            ps.Play();
            return ps;
        }

        private static void ConfigureRain(ParticleSystem ps)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 6000;
            main.startLifetime = 1.2f;
            main.startSpeed = 22f;
            main.startSize = 0.04f; // thin drop: the length comes from the stretch (lengthScale)
            main.startColor = new Color(0.78f, 0.86f, 1.0f, 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            // The box emits along its local +Z: rotated 90° on X it points down and its Z scale (1 m) is the thickness.
            shape.scale = new Vector3(26f, 26f, 1f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            // Fixed length: length by speed ignores maxParticleSize and a drop next to the camera covered half the screen.
            renderer.velocityScale = 0f;
            renderer.lengthScale = 8f;
            renderer.maxParticleSize = 0.015f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
        }

        private static void ConfigureSnow(ParticleSystem ps)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 6000;
            main.startLifetime = 4.5f;
            main.startSpeed = 2.5f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.95f, 0.98f, 1.0f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 30f, 1f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            // All three axes in the same mode (two constants): mixing modes logs an error every frame.
            velocity.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

            ps.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.015f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
        }

        private static void ConfigureSplashes(ParticleSystem ps)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 1200;
            main.startLifetime = 0.15f;
            main.startSpeed = 1.2f;
            main.startSize = 0.15f;
            main.startColor = new Color(0.8f, 0.9f, 1.0f, 0.35f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 0.5f, 24f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
        }

        private void Update()
        {
            if (anchor == null) return;
            if (targetCamera == null || !targetCamera.isActiveAndEnabled) targetCamera = Camera.main;
            if (targetCamera == null) return;

            Vector3 cameraPosition = targetCamera.transform.position;
            anchor.position = cameraPosition + Vector3.up * emitterHeight;

            roofTimer += Time.deltaTime;
            if (roofTimer >= RoofInterval)
            {
                roofTimer = 0f;
                underRoof = Physics.Raycast(cameraPosition, Vector3.up, roofCheckHeight, roofLayers, QueryTriggerInteraction.Ignore);
                // The splashes sit on the ground under the camera; with no ground nearby there are no splashes.
                hasGround = Physics.Raycast(cameraPosition + Vector3.up * 0.5f, Vector3.down, out var ground, 60f, roofLayers, QueryTriggerInteraction.Ignore);
                if (hasGround) groundHeight = ground.point.y;
            }
            if (splashSystem != null) splashSystem.transform.position = new Vector3(cameraPosition.x, groundHeight + 0.1f, cameraPosition.z);

            if (sky == null) sky = SkyController.Instance;
            if (sky == null) return;

            var blend = sky.BlendState;
            var budget = sky.Budget;
            float rainWeight = underRoof ? 0f : blend.RainWeight + blend.StormWeight;
            float snowWeight = underRoof ? 0f : blend.SnowWeight;

            if (rainSystem != null)
            {
                var emission = rainSystem.emission;
                emission.rateOverTime = rainWeight * budget.MaxRainParticles * 0.4f * blend.Intensity;
                var main = rainSystem.main;
                main.maxParticles = budget.MaxRainParticles;
            }

            if (snowSystem != null)
            {
                var emission = snowSystem.emission;
                emission.rateOverTime = snowWeight * budget.MaxSnowParticles * 0.25f * blend.Intensity;
                var main = snowSystem.main;
                main.maxParticles = budget.MaxSnowParticles;
            }

            if (splashSystem != null)
            {
                var emission = splashSystem.emission;
                emission.rateOverTime = hasGround && budget.Splashes && rainWeight > 0.1f ? rainWeight * 350f * blend.Intensity : 0f;
            }
        }
    }
}
