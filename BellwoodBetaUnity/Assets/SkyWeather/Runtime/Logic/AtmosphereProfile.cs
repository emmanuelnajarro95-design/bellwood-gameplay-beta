using System;

namespace SkyWeather
{
    /// <summary>
    /// Atmosphere values computed to drive the sky, the lighting and the fog.
    /// </summary>
    public readonly struct AtmosphereState
    {
        // Sky
        public readonly WeatherColor ZenithColor;
        public readonly WeatherColor HorizonColor;
        public readonly WeatherColor SkyGroundColor;

        // Active directional light (sun by day or moon by night)
        public readonly WeatherColor MainLightColor;
        public readonly float MainLightIntensity;
        public readonly bool IsSunLight;

        // Trilight ambient (Unity RenderSettings)
        public readonly WeatherColor AmbientSky;
        public readonly WeatherColor AmbientEquator;
        public readonly WeatherColor AmbientGround;

        // Fog (Unity RenderSettings)
        public readonly WeatherColor FogColor;
        public readonly float FogDensity;

        // Coverage and exposure
        public readonly float CloudCoverage;
        public readonly float Exposure;

        public AtmosphereState(
            WeatherColor zenithColor, WeatherColor horizonColor, WeatherColor skyGroundColor,
            WeatherColor lightColor, float lightIntensity, bool isSunLight,
            WeatherColor ambientSky, WeatherColor ambientEquator, WeatherColor ambientGround,
            WeatherColor fogColor, float fogDensity,
            float cloudCoverage, float exposure)
        {
            ZenithColor = zenithColor;
            HorizonColor = horizonColor;
            SkyGroundColor = skyGroundColor;
            MainLightColor = lightColor;
            MainLightIntensity = lightIntensity;
            IsSunLight = isSunLight;
            AmbientSky = ambientSky;
            AmbientEquator = ambientEquator;
            AmbientGround = ambientGround;
            FogColor = fogColor;
            FogDensity = fogDensity;
            CloudCoverage = cloudCoverage;
            Exposure = exposure;
        }

        public bool IsValid =>
            ZenithColor.IsValid && HorizonColor.IsValid && SkyGroundColor.IsValid &&
            MainLightColor.IsValid && !float.IsNaN(MainLightIntensity) &&
            AmbientSky.IsValid && AmbientEquator.IsValid && AmbientGround.IsValid &&
            FogColor.IsValid && !float.IsNaN(FogDensity) &&
            !float.IsNaN(CloudCoverage) && !float.IsNaN(Exposure);
    }

    /// <summary>
    /// Builds atmosphere profiles from the sun cycle and the weather state.
    /// </summary>
    public static class AtmosphereProfile
    {
        // Base palettes for the parts of the day
        // Night
        private static readonly WeatherColor NightZenith = new WeatherColor(0.015f, 0.025f, 0.060f);
        private static readonly WeatherColor NightHorizon = new WeatherColor(0.040f, 0.060f, 0.120f);
        private static readonly WeatherColor NightGround = new WeatherColor(0.010f, 0.015f, 0.025f);
        private static readonly WeatherColor NightLight = new WeatherColor(0.40f, 0.50f, 0.75f);
        private const float NightLightIntensity = 0.20f;
        private static readonly WeatherColor NightAmbientSky = new WeatherColor(0.03f, 0.04f, 0.08f);
        private static readonly WeatherColor NightAmbientEquator = new WeatherColor(0.02f, 0.03f, 0.05f);
        private static readonly WeatherColor NightAmbientGround = new WeatherColor(0.01f, 0.01f, 0.02f);
        private static readonly WeatherColor NightFog = new WeatherColor(0.02f, 0.03f, 0.07f);

        // Sunrise / sunset (stylized warm twilight)
        private static readonly WeatherColor TwilightZenith = new WeatherColor(0.20f, 0.22f, 0.45f);
        private static readonly WeatherColor TwilightHorizon = new WeatherColor(0.95f, 0.48f, 0.22f);
        private static readonly WeatherColor TwilightGround = new WeatherColor(0.12f, 0.08f, 0.06f);
        private static readonly WeatherColor TwilightLight = new WeatherColor(1.00f, 0.65f, 0.35f);
        private const float TwilightLightIntensity = 0.85f;
        private static readonly WeatherColor TwilightAmbientSky = new WeatherColor(0.25f, 0.22f, 0.40f);
        private static readonly WeatherColor TwilightAmbientEquator = new WeatherColor(0.45f, 0.28f, 0.20f);
        private static readonly WeatherColor TwilightAmbientGround = new WeatherColor(0.10f, 0.07f, 0.05f);
        private static readonly WeatherColor TwilightFog = new WeatherColor(0.70f, 0.42f, 0.28f);

        // Full day
        private static readonly WeatherColor DayZenith = new WeatherColor(0.22f, 0.48f, 0.85f);
        private static readonly WeatherColor DayHorizon = new WeatherColor(0.70f, 0.82f, 0.94f);
        private static readonly WeatherColor DayGround = new WeatherColor(0.22f, 0.24f, 0.20f);
        private static readonly WeatherColor DayLight = new WeatherColor(1.00f, 0.96f, 0.88f);
        private const float DayLightIntensity = 1.25f;
        private static readonly WeatherColor DayAmbientSky = new WeatherColor(0.35f, 0.45f, 0.60f);
        private static readonly WeatherColor DayAmbientEquator = new WeatherColor(0.40f, 0.42f, 0.45f);
        private static readonly WeatherColor DayAmbientGround = new WeatherColor(0.18f, 0.18f, 0.16f);
        private static readonly WeatherColor DayFog = new WeatherColor(0.65f, 0.78f, 0.90f);

        /// <summary>
        /// Evaluates the whole atmosphere by interpolating along the sun cycle and applying the weather changes.
        /// </summary>
        public static AtmosphereState Evaluate(in SunCycleState sun, in WeatherBlendState blend)
        {
            // 1. Base interpolation along the sun cycle (night -> twilight -> day)
            float dayFactor = sun.DayFactor;
            float twilightFactor = sun.TwilightFactor;
            float nightFactor = sun.NightFactor;

            // Blend night with day first
            WeatherColor zenith = WeatherColor.Lerp(NightZenith, DayZenith, dayFactor);
            WeatherColor horizon = WeatherColor.Lerp(NightHorizon, DayHorizon, dayFactor);
            WeatherColor ground = WeatherColor.Lerp(NightGround, DayGround, dayFactor);
            WeatherColor ambientSky = WeatherColor.Lerp(NightAmbientSky, DayAmbientSky, dayFactor);
            WeatherColor ambientEquator = WeatherColor.Lerp(NightAmbientEquator, DayAmbientEquator, dayFactor);
            WeatherColor ambientGround = WeatherColor.Lerp(NightAmbientGround, DayAmbientGround, dayFactor);
            WeatherColor fog = WeatherColor.Lerp(NightFog, DayFog, dayFactor);

            // Tint with the golden twilight tone at sunrise/sunset
            if (twilightFactor > 0.001f)
            {
                zenith = WeatherColor.Lerp(zenith, TwilightZenith, twilightFactor * 0.75f);
                horizon = WeatherColor.Lerp(horizon, TwilightHorizon, twilightFactor * 0.90f);
                ground = WeatherColor.Lerp(ground, TwilightGround, twilightFactor * 0.60f);
                ambientSky = WeatherColor.Lerp(ambientSky, TwilightAmbientSky, twilightFactor * 0.70f);
                ambientEquator = WeatherColor.Lerp(ambientEquator, TwilightAmbientEquator, twilightFactor * 0.85f);
                ambientGround = WeatherColor.Lerp(ambientGround, TwilightAmbientGround, twilightFactor * 0.60f);
                fog = WeatherColor.Lerp(fog, TwilightFog, twilightFactor * 0.85f);
            }

            // Directional light: the sun if its elevation > -2 degrees, otherwise the moon
            bool isSun = sun.SunElevation >= -2f;
            WeatherColor lightColor;
            float lightIntensity;

            if (isSun)
            {
                lightColor = WeatherColor.Lerp(TwilightLight, DayLight, dayFactor);
                lightIntensity = twilightFactor > 0f
                    ? Math.Max(0.1f, TwilightLightIntensity * twilightFactor + DayLightIntensity * dayFactor)
                    : DayLightIntensity * Math.Max(0.05f, dayFactor);
            }
            else
            {
                lightColor = NightLight;
                lightIntensity = NightLightIntensity * Math.Max(0.2f, nightFactor);
            }

            // 2. Weather modifications (multipliers and additions)
            // Clear = 0, Cloudy = 1, Rain = 2, Storm = 3, Fog = 4, Snow = 5
            float wCloudy = blend.CloudyWeight;
            float wRain = blend.RainWeight;
            float wStorm = blend.StormWeight;
            float wFog = blend.FogWeight;
            float wSnow = blend.SnowWeight;

            float greyFactor = wCloudy * 0.50f + wRain * 0.75f + wStorm * 0.88f + wFog * 0.70f + wSnow * 0.60f;
            float darkenFactor = 1f - (wCloudy * 0.25f + wRain * 0.45f + wStorm * 0.70f + wSnow * 0.15f);
            float sunLightFactor = 1f - (wCloudy * 0.50f + wRain * 0.75f + wStorm * 0.88f + wFog * 0.65f + wSnow * 0.45f);

            // Base fog density, raised by the weather
            float fogDensity = 0.0010f; // base
            fogDensity += wCloudy * 0.0020f;
            fogDensity += wRain * 0.0065f;
            fogDensity += wStorm * 0.0100f;
            fogDensity += wFog * 0.0085f; // light, stylized haze (0.03 hid a whole town)
            fogDensity += wSnow * 0.0050f;

            // Cloud coverage
            float cloudCoverage = 0.08f; // light base
            cloudCoverage += wCloudy * 0.65f;
            cloudCoverage += wRain * 0.85f;
            cloudCoverage += wStorm * 0.95f;
            cloudCoverage += wFog * 0.50f;
            cloudCoverage += wSnow * 0.70f;
            if (cloudCoverage > 1f) cloudCoverage = 1f;

            // Desaturate / darken the sky and ambient colors
            if (greyFactor > 0.001f)
            {
                WeatherColor greySky = new WeatherColor(0.35f, 0.38f, 0.42f) * darkenFactor;
                zenith = WeatherColor.Lerp(zenith * darkenFactor, greySky, greyFactor * 0.65f);
                horizon = WeatherColor.Lerp(horizon * darkenFactor, greySky, greyFactor * 0.80f);
                ambientSky = WeatherColor.Lerp(ambientSky * darkenFactor, greySky * 0.8f, greyFactor * 0.70f);
                ambientEquator = WeatherColor.Lerp(ambientEquator * darkenFactor, greySky * 0.6f, greyFactor * 0.75f);
                // The fog follows the horizon: otherwise the distant ground stays bright under a stormy sky.
                fog = WeatherColor.Lerp(fog * darkenFactor, greySky, greyFactor * 0.80f);
            }

            if (wFog > 0.001f)
            {
                WeatherColor fogTone = WeatherColor.Lerp(new WeatherColor(0.08f, 0.09f, 0.12f), new WeatherColor(0.60f, 0.64f, 0.68f), dayFactor);
                fog = WeatherColor.Lerp(fog, fogTone, wFog);
            }

            if (wSnow > 0.001f)
            {
                WeatherColor snowTone = new WeatherColor(0.85f, 0.90f, 0.98f);
                ground = WeatherColor.Lerp(ground, snowTone * 0.35f, wSnow * 0.6f);
                fog = WeatherColor.Lerp(fog, snowTone * 0.75f, wSnow * 0.4f);
            }

            lightIntensity *= Math.Max(0.05f, sunLightFactor);

            float exposure = Math.Max(0.2f, 1.0f * darkenFactor);

            return new AtmosphereState(
                zenith.Clamp01(),
                horizon.Clamp01(),
                ground.Clamp01(),
                lightColor.Clamp01(),
                Math.Max(0f, lightIntensity),
                isSun,
                ambientSky.Clamp01(),
                ambientEquator.Clamp01(),
                ambientGround.Clamp01(),
                fog.Clamp01(),
                Math.Max(0f, fogDensity),
                cloudCoverage,
                exposure);
        }
    }
}
