namespace SkyWeather
{
    /// <summary>
    /// Hardware tier or profile of the client (chooses the particle and effects budget).
    /// </summary>
    public enum WeatherTier
    {
        Pc = 0,
        PcVr = 1,
        StandaloneVr = 2,
        Mobile = 3
    }

    /// <summary>
    /// Weather effects budget for a hardware tier.
    /// </summary>
    public readonly struct WeatherBudget
    {
        public readonly int MaxRainParticles;
        public readonly int MaxSnowParticles;
        public readonly bool Lightning;
        public readonly bool ShaderClouds;
        public readonly bool Splashes;

        public WeatherBudget(
            int maxRain, int maxSnow,
            bool lightning, bool clouds, bool splashes)
        {
            MaxRainParticles = maxRain;
            MaxSnowParticles = maxSnow;
            Lightning = lightning;
            ShaderClouds = clouds;
            Splashes = splashes;
        }

        public static WeatherBudget Get(WeatherTier tier)
        {
            switch (tier)
            {
                case WeatherTier.Pc:
                    return new WeatherBudget(6000, 6000, true, true, true);
                case WeatherTier.PcVr:
                    return new WeatherBudget(2500, 2500, true, true, false);
                case WeatherTier.StandaloneVr:
                    return new WeatherBudget(800, 800, false, true, false);
                case WeatherTier.Mobile:
                default:
                    return new WeatherBudget(700, 700, false, false, false);
            }
        }
    }
}
