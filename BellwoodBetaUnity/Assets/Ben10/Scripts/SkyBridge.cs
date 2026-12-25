using System;
using SkyWeather;
using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Puente con el paquete SkyWeather: hora del dia y clima.</summary>
    public static class SkyBridge
    {
        public static readonly string[] WeatherLabels = { "AUTO", "DESPEJADO", "NUBLADO", "LLUVIA", "TORMENTA", "NIEBLA" };
        static int weatherIdx;
        static readonly float[] Presets = { 6.5f, 12f, 18f, 22f };

        public static bool Available { get { return SkyController.Instance != null; } }
        public static int WeatherIndex { get { return weatherIdx; } }

        public static void Setup(float startHour)
        {
            weatherIdx = 0;
            var sky = SkyController.Instance;
            if (sky == null) return;
            sky.ApplyRules();
            CurrentWeather.ClearManualMode();
            var local = CurrentWeather.Source as EngineWeatherSource;
            if (local != null) local.GoToHour(startHour);
            sky.RefreshNow();
        }

        public static float Hour { get { return (float)CurrentWeather.CurrentHour; } }

        public static string Clock()
        {
            int total = (int)Math.Floor(CurrentWeather.CurrentHour * 60.0);
            int h = (total / 60) % 24, m = total % 60;
            return h.ToString("00") + ":" + m.ToString("00");
        }

        public static string WeatherNow()
        {
            switch (CurrentWeather.State().Type)
            {
                case WeatherType.Clear: return "DESPEJADO";
                case WeatherType.Cloudy: return "NUBLADO";
                case WeatherType.Rain: return "LLUVIA";
                case WeatherType.Storm: return "TORMENTA";
                case WeatherType.Fog: return "NIEBLA";
                case WeatherType.Snow: return "NIEVE";
            }
            return "";
        }

        public static void CycleWeather()
        {
            weatherIdx = (weatherIdx + 1) % WeatherLabels.Length;
            if (weatherIdx == 0) CurrentWeather.ClearManualMode();
            else CurrentWeather.SetWeather((WeatherType)(weatherIdx - 1), 1f);
            if (SkyController.Instance != null) SkyController.Instance.RefreshNow();
        }

        public static void CycleTime()
        {
            double h = CurrentWeather.CurrentHour;
            float next = Presets[0];
            for (int i = 0; i < Presets.Length; i++) if (Presets[i] > h + 0.3) { next = Presets[i]; break; }
            var local = CurrentWeather.Source as EngineWeatherSource;
            if (local != null) local.GoToHour(next);
            if (SkyController.Instance != null) SkyController.Instance.RefreshNow();
        }
    }
}
