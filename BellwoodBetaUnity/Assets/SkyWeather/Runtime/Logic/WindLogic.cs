using System;

namespace SkyWeather
{
    /// <summary>
    /// Wind state computed for particle effects, shaders and cloth simulation.
    /// </summary>
    public readonly struct WindState
    {
        public readonly float DirX;
        public readonly float DirY;
        public readonly float DirZ;
        public readonly float Strength;
        public readonly float Turbulence;

        public WindState(float dirX, float dirY, float dirZ, float strength, float turbulence)
        {
            DirX = dirX;
            DirY = dirY;
            DirZ = dirZ;
            Strength = strength;
            Turbulence = turbulence;
        }

        public bool IsValid =>
            !float.IsNaN(DirX) && !float.IsNaN(DirY) && !float.IsNaN(DirZ) &&
            !float.IsNaN(Strength) && !float.IsNaN(Turbulence);
    }

    /// <summary>
    /// Pure logic that evaluates the strength and direction of the atmospheric wind.
    /// </summary>
    public static class WindLogic
    {
        public static WindState Evaluate(in WeatherBlendState blend, float directionDegrees = 45f)
        {
            float strength =
                blend.ClearWeight * 1.5f +
                blend.CloudyWeight * 3.5f +
                blend.RainWeight * 7.0f +
                blend.StormWeight * 16.0f +
                blend.FogWeight * 0.5f +
                blend.SnowWeight * 4.0f;

            float turbulence =
                blend.ClearWeight * 0.15f +
                blend.CloudyWeight * 0.30f +
                blend.RainWeight * 0.50f +
                blend.StormWeight * 0.85f +
                blend.FogWeight * 0.05f +
                blend.SnowWeight * 0.40f;

            double rad = directionDegrees * (Math.PI / 180.0);
            float dirX = (float)Math.Cos(rad);
            float dirZ = (float)Math.Sin(rad);

            return new WindState(dirX, 0f, dirZ, strength, turbulence);
        }
    }
}
