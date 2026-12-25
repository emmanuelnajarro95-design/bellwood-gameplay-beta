using System;
using UnityEngine;

namespace SkyWeather
{
    /// <summary>
    /// Where the hour and the weather come from. The default source (EngineWeatherSource) computes them from the UTC
    /// clock and the deterministic engine, so every player sees the same thing without networking. For an authoritative
    /// server, implement this interface with what arrives over the network (WeatherState already carries everything needed).
    /// </summary>
    public interface IWeatherSource
    {
        /// <summary>Clock (ms UTC) in which WeatherState.ChangeAtMs and EndMs are expressed.</summary>
        long NowMs { get; }

        /// <summary>Game hour 0..24.</summary>
        double CurrentHour { get; }

        /// <summary>Game day.</summary>
        long Day { get; }

        /// <summary>Weather of the given zone ("" = global).</summary>
        WeatherState State(string zone);
    }

    /// <summary>Local, deterministic source: UTC clock + WeatherEngine. Needs no network.</summary>
    public sealed class EngineWeatherSource : IWeatherSource
    {
        /// <summary>Milliseconds added to the UTC clock (to start at another hour). Must be the same on every machine.</summary>
        public long OffsetMs { get; set; }

        public long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + OffsetMs;
        public double CurrentHour => WorldClock.GameHour(NowMs);
        public long Day => WorldClock.Day(NowMs);
        public WeatherState State(string zone) => WeatherEngine.State(zone, NowMs);

        /// <summary>Adjusts the offset so that right now it is the given hour.</summary>
        public void GoToHour(double hour)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            OffsetMs = WorldClock.MsUntilHour(now, hour);
        }
    }

    /// <summary>
    /// Single entry point that every component reads: weather source, player zone and manual mode (for tests,
    /// cutscenes or a debug menu).
    /// </summary>
    public static class CurrentWeather
    {
        private static IWeatherSource source;
        private static string zone = WeatherRules.GlobalZone;

        /// <summary>Raised when the source, the zone or the manual mode changes.</summary>
        public static event Action Changed;

        /// <summary>Active source (EngineWeatherSource by default).</summary>
        public static IWeatherSource Source
        {
            get => source ??= new EngineWeatherSource();
            set { source = value; Changed?.Invoke(); }
        }

        /// <summary>Weather zone of the player ("" = global).</summary>
        public static string Zone
        {
            get => zone;
            set
            {
                string updated = value ?? WeatherRules.GlobalZone;
                if (updated == zone) return;
                zone = updated;
                Changed?.Invoke();
            }
        }

        /// <summary>Enters a world zone: if it is an alias (a village), uses the weather zone that surrounds it.</summary>
        public static void EnterZone(string worldZone) => Zone = WeatherEngine.WeatherZoneOf(worldZone);

        private static bool manualMode;
        private static double? manualHour;
        private static WeatherType? manualWeather;
        private static float manualIntensity = 1f;

        /// <summary>In manual mode, ManualHour and ManualWeather (when they have a value) win over the source.</summary>
        public static bool ManualMode { get => manualMode; set { manualMode = value; Changed?.Invoke(); } }
        public static double? ManualHour { get => manualHour; set { manualHour = value; Changed?.Invoke(); } }
        public static WeatherType? ManualWeather { get => manualWeather; set { manualWeather = value; Changed?.Invoke(); } }
        public static float ManualIntensity { get => manualIntensity; set { manualIntensity = Mathf.Clamp01(value); Changed?.Invoke(); } }

        /// <summary>Sets the hour by hand (turns manual mode on).</summary>
        public static void SetHour(double hour)
        {
            manualMode = true;
            manualHour = hour;
            Changed?.Invoke();
        }

        /// <summary>Sets the weather by hand (turns manual mode on).</summary>
        public static void SetWeather(WeatherType type, float intensity = 1f)
        {
            manualMode = true;
            manualWeather = type;
            manualIntensity = Mathf.Clamp01(intensity);
            Changed?.Invoke();
        }

        /// <summary>Goes back to the source.</summary>
        public static void ClearManualMode()
        {
            manualMode = false;
            manualHour = null;
            manualWeather = null;
            manualIntensity = 1f;
            Changed?.Invoke();
        }

        /// <summary>Clock of the source (ms UTC).</summary>
        public static long NowMs => Source.NowMs;

        /// <summary>Game day of the source.</summary>
        public static long Day => Source.Day;

        /// <summary>Game hour 0..24 (the manual one when active).</summary>
        public static double CurrentHour
        {
            get
            {
                if (manualMode && manualHour.HasValue)
                {
                    double h = manualHour.Value % 24.0;
                    return h < 0 ? h + 24.0 : h;
                }
                return Source.CurrentHour;
            }
        }

        /// <summary>Weather of the current zone (or of the given one); the manual one when active.</summary>
        public static WeatherState State(string queryZone = null)
        {
            string z = queryZone ?? zone;
            if (manualMode && manualWeather.HasValue) return WeatherState.Fixed(manualWeather.Value, manualIntensity, z);
            return Source.State(z);
        }

        /// <summary>Whether it is night now (before 6:00 or from 20:00 on).</summary>
        public static bool IsNight => WorldClock.IsNight(CurrentHour);

        /// <summary>Hour with a symbol, ready for a HUD: "☀ 12:30" or "☾ 22:15".</summary>
        public static string FormatHour()
        {
            double hour = CurrentHour;
            int totalMinutes = (int)Math.Floor(hour * 60.0);
            int h = (totalMinutes / 60) % 24;
            int m = totalMinutes % 60;
            return $"{(WorldClock.IsNight(hour) ? "☾" : "☀")} {h:D2}:{m:D2}";
        }

        // With "Enter Play Mode" without a domain reload, statics survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            source = null;
            zone = WeatherRules.GlobalZone;
            manualMode = false;
            manualHour = null;
            manualWeather = null;
            manualIntensity = 1f;
            Changed = null;
        }
    }
}
