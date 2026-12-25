using System;

namespace SkyWeather
{
    /// <summary>
    /// Blend weights and intensity of the weather types.
    /// Guarantees that the weights of the 6 types add up to exactly 1.0f.
    /// </summary>
    public readonly struct WeatherBlendState
    {
        public readonly float ClearWeight;
        public readonly float CloudyWeight;
        public readonly float RainWeight;
        public readonly float StormWeight;
        public readonly float FogWeight;
        public readonly float SnowWeight;

        public readonly float Intensity;
        public readonly WeatherType DominantWeather;

        public WeatherBlendState(
            float clear, float cloudy, float rain, float storm, float fog, float snow,
            float intensity, WeatherType dominant)
        {
            ClearWeight = clear;
            CloudyWeight = cloudy;
            RainWeight = rain;
            StormWeight = storm;
            FogWeight = fog;
            SnowWeight = snow;
            Intensity = intensity;
            DominantWeather = dominant;
        }

        public float GetWeight(WeatherType type)
        {
            switch (type)
            {
                case WeatherType.Clear: return ClearWeight;
                case WeatherType.Cloudy: return CloudyWeight;
                case WeatherType.Rain: return RainWeight;
                case WeatherType.Storm: return StormWeight;
                case WeatherType.Fog: return FogWeight;
                case WeatherType.Snow: return SnowWeight;
                default: return 0f;
            }
        }

        public float WeightSum =>
            ClearWeight + CloudyWeight + RainWeight + StormWeight + FogWeight + SnowWeight;
    }

    /// <summary>
    /// Computes the transition and interpolation between weather states in plain C#.
    /// </summary>
    public static class WeatherBlend
    {
        public const float DefaultTransitionSeconds = 90.0f;

        /// <summary>
        /// Computes the blend of weights between the current weather and the next one.
        /// </summary>
        public static WeatherBlendState Calculate(
            WeatherType current, float currentIntensity,
            WeatherType next, float nextIntensity,
            long changeAtMs, long nowMs,
            float transitionSeconds = DefaultTransitionSeconds)
        {
            float nextWeight;

            if (current == next || transitionSeconds <= 0.001f)
            {
                nextWeight = 0f;
            }
            else if (nowMs < changeAtMs)
            {
                nextWeight = 0f;
            }
            else
            {
                double durationMs = transitionSeconds * 1000.0;
                double elapsed = (double)(nowMs - changeAtMs);
                if (elapsed >= durationMs)
                {
                    nextWeight = 1f;
                }
                else
                {
                    float t = (float)(elapsed / durationMs);
                    if (t < 0f) t = 0f;
                    if (t > 1f) t = 1f;
                    // Hermite smoothing (smoothstep)
                    nextWeight = t * t * (3f - 2f * t);
                }
            }

            float currentWeight = 1f - nextWeight;
            float effectiveIntensity = currentIntensity * currentWeight + nextIntensity * nextWeight;

            float wClear = 0f, wCloudy = 0f, wRain = 0f, wStorm = 0f, wFog = 0f, wSnow = 0f;

            AddWeight(current, currentWeight, ref wClear, ref wCloudy, ref wRain, ref wStorm, ref wFog, ref wSnow);
            AddWeight(next, nextWeight, ref wClear, ref wCloudy, ref wRain, ref wStorm, ref wFog, ref wSnow);

            // Normalize to compensate for any floating-point error
            float sum = wClear + wCloudy + wRain + wStorm + wFog + wSnow;
            if (sum > 1e-6f)
            {
                float inv = 1f / sum;
                wClear *= inv;
                wCloudy *= inv;
                wRain *= inv;
                wStorm *= inv;
                wFog *= inv;
                wSnow *= inv;
            }
            else
            {
                wClear = 1f;
            }

            WeatherType dominant = nextWeight >= 0.5f ? next : current;

            return new WeatherBlendState(
                wClear, wCloudy, wRain, wStorm, wFog, wSnow,
                effectiveIntensity, dominant);
        }

        private static void AddWeight(
            WeatherType type, float weight,
            ref float clear, ref float cloudy, ref float rain,
            ref float storm, ref float fog, ref float snow)
        {
            switch (type)
            {
                case WeatherType.Clear: clear += weight; break;
                case WeatherType.Cloudy: cloudy += weight; break;
                case WeatherType.Rain: rain += weight; break;
                case WeatherType.Storm: storm += weight; break;
                case WeatherType.Fog: fog += weight; break;
                case WeatherType.Snow: snow += weight; break;
            }
        }
    }
}
