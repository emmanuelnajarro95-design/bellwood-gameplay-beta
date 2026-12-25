using System;

namespace SkyWeather
{
    // Sky & Weather contract (shared by the game, a .NET server and the tests).
    // Everything is deterministic: the same UTC instant gives the same hour and the same weather on any machine,
    // so several players see the same sky without sending anything over the network.

    /// <summary>Weather types. The numbers can be sent over the network: do not reorder them.</summary>
    public enum WeatherType
    {
        Clear = 0,
        Cloudy = 1,
        Rain = 2,
        Storm = 3,
        Fog = 4,
        Snow = 5
    }

    /// <summary>
    /// Clock and weather rules. They can be changed when the game starts (before asking for hours or weather);
    /// if they change mid-game, the hour and the weather jump. Every machine must use the same values.
    /// </summary>
    public static class WeatherRules
    {
        private static double realMinutesPerDay = 10.0;
        private static double minutesPerWeatherSlot = 5.0;
        private static double transitionSeconds = 30.0;

        /// <summary>Real minutes that a full game day (24 h) lasts. 10 = one day-night cycle every 10 minutes.</summary>
        public static double RealMinutesPerDay
        {
            get => realMinutesPerDay;
            set => realMinutesPerDay = Math.Max(0.1, value);
        }

        /// <summary>Average game seconds per real second; the instantaneous rate varies with the hour.</summary>
        public static double Scale => 24.0 * 60.0 / RealMinutesPerDay;

        /// <summary>How many real minutes pass between possible weather changes in a zone.</summary>
        public static double MinutesPerWeatherSlot
        {
            get => minutesPerWeatherSlot;
            set => minutesPerWeatherSlot = Math.Max(0.1, value);
        }

        /// <summary>Real seconds that the transition from one weather to the next lasts.</summary>
        public static double TransitionSeconds
        {
            get => transitionSeconds;
            set => transitionSeconds = Math.Max(0.0, Math.Min(value, MinutesPerWeatherSlot * 60.0));
        }

        /// <summary>Default zone (the whole world) when there is no more specific one.</summary>
        public const string GlobalZone = "";

        /// <summary>Goes back to the factory values (useful in tests).</summary>
        public static void Reset()
        {
            realMinutesPerDay = 10.0;
            minutesPerWeatherSlot = 5.0;
            transitionSeconds = 30.0;
        }
    }
}
