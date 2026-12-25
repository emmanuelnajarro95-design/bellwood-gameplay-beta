using System;

namespace SkyWeather
{
    /// <summary>
    /// Per-biome weather Markov chains (plain, deterministic C#).
    /// Each table row holds the weights (summing to 100) of the types in the order of `Types`; the table depends on the
    /// game hour of the slot that starts (less rain and more fog at night; fog wins from 5 to 8).
    /// </summary>
    public static class WeatherChain
    {
        /// <summary>Types in a fixed order (the numbers travel over the network: do not reorder).</summary>
        public static readonly WeatherType[] Types =
        {
            WeatherType.Clear, WeatherType.Cloudy, WeatherType.Rain,
            WeatherType.Storm, WeatherType.Fog, WeatherType.Snow
        };

        public static class Biomes
        {
            public const string Meadow = "meadow";
            public const string Forest = "forest";
            public const string Mountains = "mountains";
            public const string Coast = "coast";
        }

        // Rows: Clear, Cloudy, Rain, Storm, Fog, Snow. Never Storm→Clear.
        private static readonly int[][] MeadowDay =
        {
            new[] { 62, 27,  8,  0,  3, 0 },
            new[] { 30, 48, 15,  2,  5, 0 },
            new[] { 10, 50, 30,  8,  2, 0 },
            new[] {  0, 55, 40,  5,  0, 0 },
            new[] { 35, 25,  2,  0, 38, 0 },
            new[] {  0,  0,  0,  0,  0, 0 }, // Snow never happens on the meadow
        };

        private static readonly int[][] MeadowDawn =
        {
            new[] { 45, 30,  7,  0, 18, 0 },
            new[] { 18, 45, 13,  2, 22, 0 },
            new[] {  6, 42, 28,  8, 16, 0 },
            new[] {  0, 50, 36,  6,  8, 0 },
            new[] { 22, 20,  2,  0, 56, 0 },
            new[] {  0,  0,  0,  0,  0, 0 },
        };

        private static readonly int[][] MeadowNight =
        {
            new[] { 70, 22,  1,  0,  7, 0 },
            new[] { 32, 52,  8,  1,  7, 0 },
            new[] { 10, 56, 24,  5,  5, 0 },
            new[] {  0, 60, 36,  4,  0, 0 },
            new[] { 40, 26,  1,  0, 33, 0 },
            new[] {  0,  0,  0,  0,  0, 0 },
        };

        private static readonly int[][] ForestDay =
        {
            new[] { 48, 32,  8,  0, 10,  2 },
            new[] { 20, 50, 16,  2, 10,  2 },
            new[] {  6, 46, 30, 10,  6,  2 },
            new[] {  0, 52, 36,  8,  2,  2 },
            new[] { 25, 22,  3,  0, 48,  2 },
            new[] { 10, 30,  0,  0, 18, 42 },
        };

        private static readonly int[][] ForestDawn =
        {
            new[] { 32, 34,  6,  0, 26,  2 },
            new[] { 12, 46, 12,  2, 26,  2 },
            new[] {  4, 38, 26,  8, 22,  2 },
            new[] {  0, 44, 34,  6, 14,  2 },
            new[] { 12, 20,  2,  0, 64,  2 },
            new[] {  8, 26,  0,  0, 26, 40 },
        };

        private static readonly int[][] ForestNight =
        {
            new[] { 56, 30,  4,  0,  7,  3 },
            new[] { 22, 54, 12,  1,  8,  3 },
            new[] {  6, 52, 26,  6,  7,  3 },
            new[] {  0, 58, 32,  4,  3,  3 },
            new[] { 30, 24,  2,  0, 41,  3 },
            new[] { 12, 34,  0,  0, 15, 39 },
        };

        private static readonly int[][] MountainsDay =
        {
            new[] { 52, 30,  0,  0,  6, 12 },
            new[] { 20, 46,  0,  1, 11, 22 },
            new[] {  8, 52,  0,  8,  4, 28 },
            new[] {  0, 46,  0, 14,  2, 38 },
            new[] { 28, 22,  0,  0, 34, 16 },
            new[] { 12, 26,  0,  1, 15, 46 },
        };

        private static readonly int[][] MountainsDawn =
        {
            new[] { 40, 30,  0,  0, 16, 14 },
            new[] { 14, 42,  0,  1, 22, 21 },
            new[] {  5, 46,  0,  7, 14, 28 },
            new[] {  0, 42,  0, 12,  8, 38 },
            new[] { 18, 22,  0,  0, 44, 16 },
            new[] { 10, 24,  0,  1, 21, 44 },
        };

        private static readonly int[][] MountainsNight =
        {
            new[] { 58, 28,  0,  0,  4, 10 },
            new[] { 22, 50,  0,  1,  7, 20 },
            new[] { 10, 54,  0,  6,  2, 28 },
            new[] {  0, 50,  0, 12,  0, 38 },
            new[] { 32, 24,  0,  0, 28, 16 },
            new[] { 14, 30,  0,  1, 10, 45 },
        };

        private static readonly int[][] CoastDay =
        {
            new[] { 50, 30, 10,  0,  8, 2 },
            new[] { 22, 46, 18,  2, 10, 2 },
            new[] {  6, 46, 30, 10,  6, 2 },
            new[] {  0, 50, 38,  8,  2, 2 },
            new[] { 20, 20,  4,  0, 54, 2 },
            new[] { 10, 32,  0,  0, 20, 38 },
        };

        private static readonly int[][] CoastDawn =
        {
            new[] { 36, 30,  8,  0, 24, 2 },
            new[] { 14, 42, 14,  2, 26, 2 },
            new[] {  4, 40, 26,  8, 20, 2 },
            new[] {  0, 44, 36,  6, 12, 2 },
            new[] { 10, 18,  3,  0, 67, 2 },
            new[] {  8, 28,  0,  0, 26, 38 },
        };

        private static readonly int[][] CoastNight =
        {
            new[] { 56, 28,  5,  0,  8, 3 },
            new[] { 24, 48, 12,  1, 12, 3 },
            new[] {  6, 50, 26,  6,  9, 3 },
            new[] {  0, 54, 32,  5,  6, 3 },
            new[] { 24, 22,  3,  0, 48, 3 },
            new[] { 12, 34,  0,  0, 16, 38 },
        };

        private static readonly int[][][] Meadow = Combine(MeadowDay, MeadowDawn, MeadowNight);
        private static readonly int[][][] Forest = Combine(ForestDay, ForestDawn, ForestNight);
        private static readonly int[][][] Mountains = Combine(MountainsDay, MountainsDawn, MountainsNight);
        private static readonly int[][][] Coast = Combine(CoastDay, CoastDawn, CoastNight);

        /// <summary>Whether the biome can have that type (no rain in the mountains; no snow on the meadow or the coast).</summary>
        public static bool IsAllowed(string biome, WeatherType type)
        {
            switch (Normalize(biome))
            {
                case Biomes.Mountains: return type != WeatherType.Rain;
                case Biomes.Meadow:
                case Biomes.Coast: return type != WeatherType.Snow;
                default: return true;
            }
        }

        /// <summary>Transition table of the biome at that game hour (24 tables per biome).</summary>
        public static int[][] Table(string biome, double gameHour)
        {
            int hour = (int)Math.Floor(Math.Max(0.0, Math.Min(23.999, gameHour)));
            switch (Normalize(biome))
            {
                case Biomes.Mountains: return Mountains[hour];
                case Biomes.Forest: return Forest[hour];
                case Biomes.Coast: return Coast[hour];
                default: return Meadow[hour];
            }
        }

        /// <summary>Picks the destination with a 0..100 weight from the row of weights.</summary>
        public static WeatherType Pick(int[] weights, double weight)
        {
            if (weights == null) return WeatherType.Clear;
            double accumulated = weight;
            for (int i = 0; i < weights.Length && i < Types.Length; i++)
            {
                if (weights[i] <= 0) continue;
                if (accumulated < weights[i]) return Types[i];
                accumulated -= weights[i];
            }
            for (int i = Math.Min(weights.Length, Types.Length) - 1; i >= 0; i--)
                if (weights[i] > 0) return Types[i];
            return WeatherType.Clear;
        }

        /// <summary>
        /// Maps any biome name (for example from a world generator recipe) to one of the four biomes with a table.
        /// Spanish biome names are recognized too, so older recipes keep working.
        /// </summary>
        public static string Normalize(string biome)
        {
            if (string.IsNullOrEmpty(biome)) return Biomes.Meadow;
            string b = biome.ToLowerInvariant();
            if (b.Contains("mount") || b.Contains("snow") || b.Contains("mont") || b.Contains("cumbre") || b.Contains("sierra") || b.Contains("nevad") || b.Contains("roca")) return Biomes.Mountains;
            if (b.Contains("forest") || b.Contains("jungle") || b.Contains("bosque") || b.Contains("hondonada") || b.Contains("selva")) return Biomes.Forest;
            if (b.Contains("coast") || b.Contains("beach") || b.Contains("river") || b.Contains("costa") || b.Contains("rivera") || b.Contains("fluvial") || b.Contains("vega") || b.Contains("mar") || b.Contains("orilla") || b.Contains("rio")) return Biomes.Coast;
            return Biomes.Meadow;
        }

        // Builds the 24 hours: 0-4 and 20-23 night, 5-7 dawn, 8-19 day.
        private static int[][][] Combine(int[][] day, int[][] dawn, int[][] night)
        {
            ReducePrecipitation(day);
            ReducePrecipitation(dawn);
            ReducePrecipitation(night);
            var hours = new int[24][][];
            for (int h = 0; h < 24; h++) hours[h] = h < 5 || h >= 20 ? night : h < 8 ? dawn : day;
            return hours;
        }

        // Precipitation starts rarely and always ends when the slot ends.
        private static void ReducePrecipitation(int[][] table)
        {
            for (int source = 0; source < table.Length; source++)
            {
                int[] row = table[source];
                if (row[(int)WeatherType.Clear] == 0 && row[(int)WeatherType.Cloudy] == 0) continue;
                bool precipitating = source == (int)WeatherType.Rain || source == (int)WeatherType.Storm || source == (int)WeatherType.Snow;
                int released = 0;
                foreach (WeatherType type in new[] { WeatherType.Rain, WeatherType.Storm, WeatherType.Snow })
                {
                    int index = (int)type;
                    int updated = precipitating ? 0 : row[index] == 0 ? 0
                        : type == WeatherType.Storm ? row[index] : Math.Max(1, row[index] / 4);
                    released += row[index] - updated;
                    row[index] = updated;
                }
                row[precipitating ? (int)WeatherType.Cloudy : (int)WeatherType.Clear] += released;
            }
        }
    }

    /// <summary>Deterministic hash shared by the weather (uses neither Random nor the system culture).</summary>
    public static class Deterministic
    {
        /// <summary>Mixes an integer (MurmurHash3-style finalizer): flips almost every bit.</summary>
        public static int Mix(int value)
        {
            unchecked
            {
                uint h = (uint)value;
                h ^= h >> 16;
                h *= 0x85EBCA6B;
                h ^= h >> 13;
                h *= 0xC2B2AE35;
                h ^= h >> 16;
                return (int)h;
            }
        }

        /// <summary>Stable hash of a string (32-bit FNV-1a).</summary>
        public static int Hash(string text)
        {
            unchecked
            {
                uint h = 2166136261;
                if (!string.IsNullOrEmpty(text))
                    for (int i = 0; i < text.Length; i++) { h ^= text[i]; h *= 16777619; }
                return (int)h;
            }
        }
    }
}
