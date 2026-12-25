using UnityEngine;
using UnityEngine.Serialization;

namespace SkyWeather
{
    /// <summary>
    /// Raindrops on water. The package has no water of its own: hook yours up by assigning HeightFinder and
    /// RippleEmitter (the "World Forge Integration" sample does it with World Forge's water). Without them it does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Sky and Weather/Rain Ripples")]
    public sealed class RainRipples : MonoBehaviour
    {
        /// <summary>Returns true and the water height under the point, or false if there is no water.</summary>
        public delegate bool FindWaterHeight(Vector3 point, out float height);

        /// <summary>Emits a ripple at the point: (point on the water, radius in meters, strength; negative = dip).</summary>
        public delegate void EmitWaterRipple(Vector3 point, float radius, float strength);

        public static FindWaterHeight HeightFinder;
        public static EmitWaterRipple RippleEmitter;

        [Tooltip("Seconds between drops.")]
        [Range(0.02f, 0.5f)]
        [FormerlySerializedAs("intervalo")]
        [SerializeField] private float interval = 0.2f;

        [Tooltip("Radius around the camera where the drops fall, in meters.")]
        [Range(2f, 30f)]
        [FormerlySerializedAs("radioMuestreo")]
        [SerializeField] private float sampleRadius = 10f;

        [Tooltip("Reference camera. Empty = Camera.main.")]
        [FormerlySerializedAs("camara")]
        [SerializeField] private Camera targetCamera;

        private SkyController sky;
        private float timer;

        private void Start()
        {
            sky = GetComponent<SkyController>();
            if (sky == null) sky = SkyController.Instance;
        }

        private void Update()
        {
            if (HeightFinder == null || RippleEmitter == null) return;
            if (sky == null) sky = SkyController.Instance;
            if (sky == null) return;

            float rainWeight = sky.BlendState.RainWeight + sky.BlendState.StormWeight;
            if (rainWeight < 0.15f) return;

            timer += Time.deltaTime;
            if (timer < interval) return;
            timer = 0f;

            if (targetCamera == null || !targetCamera.isActiveAndEnabled) targetCamera = Camera.main;
            if (targetCamera == null) return;

            Vector3 cameraPosition = targetCamera.transform.position;
            var point = new Vector3(
                cameraPosition.x + Random.Range(-sampleRadius, sampleRadius),
                cameraPosition.y,
                cameraPosition.z + Random.Range(-sampleRadius, sampleRadius));

            if (!HeightFinder(point, out float waterHeight)) return;
            if (Mathf.Abs(cameraPosition.y - waterHeight) > 15f) return; // water too far away to notice
            RippleEmitter(new Vector3(point.x, waterHeight, point.z), Random.Range(0.25f, 0.45f), -Random.Range(0.2f, 0.5f) * rainWeight);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HeightFinder = null;
            RippleEmitter = null;
        }
    }
}
