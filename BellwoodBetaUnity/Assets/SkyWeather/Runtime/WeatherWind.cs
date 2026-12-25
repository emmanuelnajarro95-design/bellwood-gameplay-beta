using UnityEngine;
using UnityEngine.Serialization;

namespace SkyWeather
{
    /// <summary>
    /// Wind driven by the weather. Publishes the global shader variable <c>_WeatherWind</c> (xyz = direction × strength,
    /// w = turbulence) so vegetation, water or cloth can read it, and exposes it through the static properties.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Sky and Weather/Wind")]
    public sealed class WeatherWind : MonoBehaviour
    {
        /// <summary>Name of the global shader variable.</summary>
        public const string ShaderProperty = "_WeatherWind";

        [Tooltip("Direction the wind comes from, in degrees (0 = East, 90 = North).")]
        [Range(0f, 360f)]
        [FormerlySerializedAs("direccionGrados")]
        [SerializeField] private float directionDegrees = 55f;

        [Tooltip("Strength multiplier.")]
        [Range(0f, 3f)]
        [FormerlySerializedAs("escalaFuerza")]
        [SerializeField] private float strengthScale = 1f;

        private SkyController sky;
        private static readonly int WindProperty = Shader.PropertyToID(ShaderProperty);

        /// <summary>Normalized horizontal direction the wind blows towards.</summary>
        public static Vector3 Direction { get; private set; } = Vector3.forward;
        /// <summary>Strength (scaled by the weather and by strengthScale).</summary>
        public static float Strength { get; private set; }
        /// <summary>Turbulence 0..1.</summary>
        public static float Turbulence { get; private set; }
        /// <summary>Direction × strength.</summary>
        public static Vector3 Vector => Direction * Strength;

        /// <summary>Raised every frame with (direction, strength, turbulence): hook it to your cloth or vegetation system.</summary>
        public static event System.Action<Vector3, float, float> Updated;

        private void Start()
        {
            sky = GetComponent<SkyController>();
            if (sky == null) sky = SkyController.Instance;
            Refresh();
        }

        private void Update() => Refresh();

        private void OnDisable()
        {
            Strength = 0f;
            Turbulence = 0f;
            Shader.SetGlobalVector(WindProperty, Vector4.zero);
        }

        private void Refresh()
        {
            if (sky == null) sky = SkyController.Instance;
            if (sky == null) return;

            var state = WindLogic.Evaluate(sky.BlendState, directionDegrees);
            Direction = new Vector3(state.DirX, state.DirY, state.DirZ);
            Strength = state.Strength * strengthScale;
            Turbulence = state.Turbulence;

            Vector3 v = Vector;
            Shader.SetGlobalVector(WindProperty, new Vector4(v.x, v.y, v.z, Turbulence));
            Updated?.Invoke(Direction, Strength, Turbulence);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Direction = Vector3.forward;
            Strength = 0f;
            Turbulence = 0f;
            Updated = null;
        }
    }
}
