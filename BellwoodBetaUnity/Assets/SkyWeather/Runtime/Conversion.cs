using System;
using UnityEngine;

namespace SkyWeather
{
    /// <summary>Conversion between the pure logic types and the UnityEngine ones, and hardware tier detection.</summary>
    public static class Conversion
    {
        public static Color ToColor(in WeatherColor c) => new Color(c.R, c.G, c.B, c.A);

        public static WeatherColor ToWeatherColor(in Color c) => new WeatherColor(c.r, c.g, c.b, c.a);

        /// <summary>
        /// Tier from the platform: mobile, PC, PC with headset or standalone headset (Android with XR on).
        /// XR is queried through reflection so the package does not depend on the XR module.
        /// </summary>
        public static WeatherTier DetectTier()
        {
            bool xr = IsXrActive();
            if (Application.isMobilePlatform) return xr ? WeatherTier.StandaloneVr : WeatherTier.Mobile;
            return xr ? WeatherTier.PcVr : WeatherTier.Pc;
        }

        private static System.Reflection.PropertyInfo xrProperty;
        private static bool xrLookedUp;

        private static bool IsXrActive()
        {
            try
            {
                if (!xrLookedUp)
                {
                    xrLookedUp = true;
                    xrProperty = Type.GetType("UnityEngine.XR.XRSettings, UnityEngine.XRModule")?.GetProperty("enabled");
                }
                return xrProperty != null && (bool)xrProperty.GetValue(null);
            }
            catch
            {
                return false;
            }
        }
    }
}
