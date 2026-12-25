using UnityEngine;
using UnityEngine.Serialization;

namespace SkyWeather
{
    /// <summary>
    /// On-screen test panel (IMGUI): shows the hour and the weather and lets you change them by hand.
    /// Meant for the demo and for debugging; remove it from your final game or disable it.
    /// </summary>
    [AddComponentMenu("Sky and Weather/Test Panel")]
    public sealed class WeatherPanel : MonoBehaviour
    {
        [Tooltip("Key that shows or hides the panel (only with the legacy Input Manager enabled).")]
        [FormerlySerializedAs("teclaMostrar")]
        [SerializeField] private KeyCode toggleKey = KeyCode.F2;
        [SerializeField] private bool visible = true;
        [Tooltip("Panel scale (useful on high-density screens).")]
        [Range(0.75f, 3f)]
        [FormerlySerializedAs("escala")]
        [SerializeField] private float scale = 1f;

        private float hourSlider = 12f;
        private float intensity = 1f;
        private static readonly string[] Names = { "Clear", "Cloudy", "Rain", "Storm", "Fog", "Snow" };

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(toggleKey)) visible = !visible;
#endif
        }

        private void OnGUI()
        {
            if (!visible) return;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUILayout.BeginArea(new Rect(12f, 12f, 300f, 330f), GUI.skin.box);
            var weather = CurrentWeather.State();
            GUILayout.Label($"<b>Sky & Weather</b>   {CurrentWeather.FormatHour()}   day {CurrentWeather.Day}", Style());
            GUILayout.Label($"Zone: {(string.IsNullOrEmpty(CurrentWeather.Zone) ? "global" : CurrentWeather.Zone)}");
            GUILayout.Label($"Weather: {weather.Type} ({weather.Intensity:P0}) → {weather.Next}");
            GUILayout.Label(CurrentWeather.ManualMode ? "Mode: manual" : "Mode: clock and engine");

            GUILayout.Space(6f);
            GUILayout.Label($"Hour: {hourSlider:00.0}");
            float updated = GUILayout.HorizontalSlider(hourSlider, 0f, 24f);
            if (!Mathf.Approximately(updated, hourSlider))
            {
                hourSlider = updated;
                CurrentWeather.SetHour(hourSlider);
                RefreshSky();
            }

            GUILayout.Space(8f);
            GUILayout.Label($"Intensity: {intensity:P0}");
            intensity = GUILayout.HorizontalSlider(intensity, 0f, 1f);
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int i = row * 3; i < row * 3 + 3; i++)
                {
                    if (!GUILayout.Button(Names[i])) continue;
                    CurrentWeather.SetWeather((WeatherType)i, intensity);
                    RefreshSky();
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);
            if (GUILayout.Button("Back to Clock and Engine"))
            {
                CurrentWeather.ClearManualMode();
                RefreshSky();
            }
            GUILayout.Label($"<size=10>{toggleKey}: show or hide</size>", Style());
            GUILayout.EndArea();
            GUI.matrix = matrix;
        }

        private static void RefreshSky()
        {
            if (SkyController.Instance != null) SkyController.Instance.RefreshNow();
        }

        private static GUIStyle style;
        private static GUIStyle Style() => style ??= new GUIStyle(GUI.skin.label) { richText = true };
    }
}
