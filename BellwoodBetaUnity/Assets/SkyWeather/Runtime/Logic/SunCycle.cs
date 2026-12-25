using System;

namespace SkyWeather
{
    /// <summary>
    /// State of the day/night cycle and the astronomical positions of the sun and the moon.
    /// </summary>
    public readonly struct SunCycleState
    {
        public readonly double Hour;
        public readonly float SunElevation;
        public readonly float SunAzimuth;
        public readonly float MoonElevation;
        public readonly float MoonAzimuth;

        // Continuous factors normalized to 0..1
        public readonly float DayFactor;
        public readonly float TwilightFactor;
        public readonly float NightFactor;

        // Unit vector pointing TOWARDS the sun
        public readonly float SunDirX;
        public readonly float SunDirY;
        public readonly float SunDirZ;

        // Unit vector pointing TOWARDS the moon
        public readonly float MoonDirX;
        public readonly float MoonDirY;
        public readonly float MoonDirZ;

        public SunCycleState(
            double hour,
            float sunElevation, float sunAzimuth,
            float moonElevation, float moonAzimuth,
            float dayFactor, float twilightFactor, float nightFactor,
            float sunX, float sunY, float sunZ,
            float moonX, float moonY, float moonZ)
        {
            Hour = hour;
            SunElevation = sunElevation;
            SunAzimuth = sunAzimuth;
            MoonElevation = moonElevation;
            MoonAzimuth = moonAzimuth;
            DayFactor = dayFactor;
            TwilightFactor = twilightFactor;
            NightFactor = nightFactor;
            SunDirX = sunX;
            SunDirY = sunY;
            SunDirZ = sunZ;
            MoonDirX = moonX;
            MoonDirY = moonY;
            MoonDirZ = moonZ;
        }
    }

    /// <summary>
    /// Sun position, moon position and time-of-day transition factors in plain C#.
    /// </summary>
    public static class SunCycle
    {
        private const double Rad2Deg = 180.0 / Math.PI;
        private const double Deg2Rad = Math.PI / 180.0;

        /// <summary>
        /// Evaluates the sun and moon positions for the given hour (0..24) and latitude in degrees.
        /// </summary>
        public static SunCycleState Evaluate(double hour, float latitudeDegrees = 35f)
        {
            // Normalize the hour to the range [0, 24)
            double h = hour % 24.0;
            if (h < 0.0) h += 24.0;

            double latRad = latitudeDegrees * Deg2Rad;
            double cosLat = Math.Cos(latRad);
            double sinLat = Math.Sin(latRad);

            // Hour angle: 0 at 12:00, PI at 00:00 (15 degrees per hour)
            double hourAngle = (h - 12.0) * (Math.PI / 12.0);
            double cosH = Math.Cos(hourAngle);
            double sinH = Math.Sin(hourAngle);

            // Sun elevation and vector (declination ~0 for an even balance)
            double sunY = cosLat * cosH; // Positive at noon, negative at midnight
            double sunX = -sinH;
            double sunZ = -sinLat * cosH;

            // Normalize the sun direction vector
            double sunLength = Math.Sqrt(sunX * sunX + sunY * sunY + sunZ * sunZ);
            if (sunLength > 1e-6)
            {
                sunX /= sunLength;
                sunY /= sunLength;
                sunZ /= sunLength;
            }
            else
            {
                sunX = 0; sunY = 1; sunZ = 0;
            }

            float sunElevation = (float)(Math.Asin(Math.Max(-1.0, Math.Min(1.0, sunY))) * Rad2Deg);
            float sunAzimuth = (float)(Math.Atan2(sunX, sunZ) * Rad2Deg);
            if (sunAzimuth < 0f) sunAzimuth += 360f;

            // Moon: astronomically opposite
            double moonX = -sunX;
            double moonY = -sunY;
            double moonZ = -sunZ;

            float moonElevation = (float)(Math.Asin(Math.Max(-1.0, Math.Min(1.0, moonY))) * Rad2Deg);
            float moonAzimuth = (float)(Math.Atan2(moonX, moonZ) * Rad2Deg);
            if (moonAzimuth < 0f) moonAzimuth += 360f;

            // Smooth light factors
            // Day factor: 1 in full sun, 0 at night, smooth transition at twilight
            float tDay = SmoothStep(-4f, 10f, sunElevation);
            // Night factor: 1 with full moon light, 0 by day
            float tNight = SmoothStep(-4f, 10f, moonElevation);
            // Sunset/sunrise factor: peaks when the sun is near the horizon (+/- 10 degrees)
            float horizonDistance = Math.Abs(sunElevation);
            float tTwilight = horizonDistance <= 10f ? (1f - horizonDistance / 10f) : 0f;
            tTwilight = tTwilight * tTwilight * (3f - 2f * tTwilight);

            return new SunCycleState(
                h,
                sunElevation, sunAzimuth,
                moonElevation, moonAzimuth,
                tDay, tTwilight, tNight,
                (float)sunX, (float)sunY, (float)sunZ,
                (float)moonX, (float)moonY, (float)moonZ);
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            if (x <= edge0) return 0f;
            if (x >= edge1) return 1f;
            float t = (x - edge0) / (edge1 - edge0);
            return t * t * (3f - 2f * t);
        }
    }
}
