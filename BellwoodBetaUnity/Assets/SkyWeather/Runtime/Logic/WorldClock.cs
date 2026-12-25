using System;

namespace SkyWeather
{
    /// <summary>
    /// World clock (plain C#): turns a UTC instant into a game hour and day.
    /// It is deterministic and stateless: every machine gives the same result for the same instantMs.
    /// It is enough that all of them use the real UTC time (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).
    /// </summary>
    public static class WorldClock
    {
        /// <summary>Fixed origin of the clock: 2026-01-01 00:00 UTC, which is 06:00 game time (sunrise).</summary>
        public static readonly long OriginMs = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

        /// <summary>Game hour of the origin: the game day starts at midnight, but the world is born at sunrise.</summary>
        public const double OriginHour = 6.0;

        /// <summary>Game day (whole number) at the given instant.</summary>
        public static long Day(long instantMs) => DayFromOrigin(GameDays(instantMs));

        /// <summary>Game hour 0..24 (never reaching 24) at the given instant.</summary>
        public static double GameHour(long instantMs)
        {
            double days = GameDays(instantMs);
            double hour = HourFromPhase(days - Math.Floor(days));
            if (hour >= 24.0) hour -= 24.0;
            return hour;
        }

        /// <summary>Advances a received game hour (for example from a server) at the same variable rate as the clock.</summary>
        public static double AdvanceHour(double gameHour, double realSeconds)
        {
            double hour = gameHour < OriginHour ? gameHour + 24.0 : gameHour;
            double phase = PhaseFromHour(hour) + realSeconds / (WeatherRules.RealMinutesPerDay * 60.0);
            phase -= Math.Floor(phase);
            hour = HourFromPhase(phase);
            return hour >= 24.0 ? hour - 24.0 : hour;
        }

        /// <summary>
        /// Real milliseconds (0 up to one day) to add to instantMs so the clock shows the given hour.
        /// Use it to start the world at a specific hour without breaking determinism (everyone adds the same offset).
        /// </summary>
        public static long MsUntilHour(long instantMs, double targetHour)
        {
            double target = targetHour % 24.0;
            if (target < 0) target += 24.0;
            double currentPhase = PhaseFromHour(Unwrap(GameHour(instantMs)));
            double targetPhase = PhaseFromHour(Unwrap(target));
            double delta = targetPhase - currentPhase;
            delta -= Math.Floor(delta);
            return (long)Math.Round(delta * WeatherRules.RealMinutesPerDay * 60000.0);
        }

        // The cycle starts at 6:00: the small hours are counted as 24..30.
        private static double Unwrap(double hour) => hour < OriginHour ? hour + 24.0 : hour;

        // Sunrise: 4 % of the cycle; daylight: 70 %; sunset: 4 %; night: 22 %.
        private static double HourFromPhase(double phase)
        {
            if (phase < 0.04) return 6.0 + phase * (2.0 / 0.04);
            if (phase < 0.74) return 8.0 + (phase - 0.04) * (10.0 / 0.70);
            if (phase < 0.78) return 18.0 + (phase - 0.74) * (2.0 / 0.04);
            return 20.0 + (phase - 0.78) * (10.0 / 0.22);
        }

        private static double PhaseFromHour(double hour)
        {
            if (hour < 8.0) return (hour - 6.0) * (0.04 / 2.0);
            if (hour < 18.0) return 0.04 + (hour - 8.0) * (0.70 / 10.0);
            if (hour < 20.0) return 0.74 + (hour - 18.0) * (0.04 / 2.0);
            return 0.78 + (hour - 20.0) * (0.22 / 10.0);
        }

        /// <summary>True at night: before 6:00 or from 20:00 on.</summary>
        public static bool IsNight(double gameHour) => gameHour < 6.0 || gameHour >= 20.0;

        /// <summary>Number of complete weather slots since the Unix epoch (the world's slot clock).</summary>
        // Integer division rounded down (also for instants before the epoch).
        public static long Slot(long instantMs) => instantMs >= 0 ? instantMs / SlotMs : (instantMs - SlotMs + 1) / SlotMs;

        /// <summary>Instant (ms UTC) at which the given slot starts.</summary>
        public static long SlotStartMs(long slot) => slot * SlotMs;

        /// <summary>Length of a weather slot in milliseconds.</summary>
        public static long SlotMs => (long)(WeatherRules.MinutesPerWeatherSlot * 60000.0);

        /// <summary>Average scale of the contract; the hour advances at a variable rate.</summary>
        public static double Scale => WeatherRules.Scale;

        // Game days (with fraction) elapsed since OriginMs.
        private static double GameDays(long instantMs)
        {
            double realMinutes = (instantMs - OriginMs) / 60000.0;
            double days = realMinutes / WeatherRules.RealMinutesPerDay;
            return days;
        }

        // Game calendar day: each game day starts when the game hour crosses 0 (midnight).
        private static long DayFromOrigin(double days)
        {
            double hourInFraction = HourFromPhase(days - Math.Floor(days));
            long day = (long)Math.Floor(days);
            return day + (hourInFraction >= 24.0 ? 1 : 0);
        }
    }
}
