using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkyWeather
{
    /// <summary>
    /// Weather engine: plain C#, no persisted state, deterministic.
    ///
    /// How it is Markov and stateless at the same time: slot 0 of the clock is a fixed "anchor" slot (AnchorType) and
    /// slot N is obtained from the previous type by applying one step of the biome's transition table, whose randomness
    /// comes from hash(seed, zone, slot). Near the start of the clock it walks back to the anchor, and from Depth slots
    /// on only back to Slot(N) - Depth; each walk costs at most 8 steps and never looks into the future, so any machine
    /// that evaluates the same slot gets the same weather.
    /// The table also depends on the game hour of the slot: less rain and more fog at night, and fog is more likely
    /// between 5 and 8 (see WeatherChain.Table).
    ///
    /// Zones: the global zone ("") always exists with the meadow biome. Register your own with RegisterZone and, if
    /// a village must share the sky of its surroundings, with RegisterAlias.
    /// </summary>
    public static class WeatherEngine
    {
        /// <summary>Factory seed.</summary>
        public const int DefaultSeed = 0x4D4F44;

        /// <summary>Maximum number of slots walked back when computing a slot.</summary>
        public const int Depth = 8;

        /// <summary>Anchor slot at the start of the clock (never Clear, so the chain starts plausibly).</summary>
        public const WeatherType AnchorType = WeatherType.Cloudy;

        /// <summary>World seed: changing it changes every weather chain. Every machine must use the same one.</summary>
        public static int Seed { get; set; } = DefaultSeed;

        /// <summary>Length of a weather slot in milliseconds.</summary>
        public static long SlotMs => (long)(WeatherRules.MinutesPerWeatherSlot * 60000.0);

        private static readonly object gate = new object();

        // Forced weather (in memory, not persisted).
        private static readonly Dictionary<string, ForcedWeather> forced = new Dictionary<string, ForcedWeather>(StringComparer.Ordinal);
        private const string AllZones = "*";
        private struct ForcedWeather { public WeatherType Type; public long UntilMs; }

        // Registered zones (id → biome) and aliases (world zone → weather zone).
        private static readonly Dictionary<string, string> zones = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> aliases = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Registers (or changes the biome of) a weather zone. The biome is normalized with WeatherChain.Normalize.</summary>
        public static void RegisterZone(string zone, string biome)
        {
            if (string.IsNullOrEmpty(zone)) return;
            lock (gate) zones[zone] = WeatherChain.Normalize(biome);
        }

        /// <summary>Makes a world zone (for example a village) use the weather of another, already registered zone.</summary>
        public static void RegisterAlias(string worldZone, string weatherZone)
        {
            if (string.IsNullOrEmpty(worldZone)) return;
            lock (gate) aliases[worldZone] = weatherZone ?? WeatherRules.GlobalZone;
        }

        /// <summary>Removes every zone and alias (the global zone keeps existing).</summary>
        public static void ClearZones()
        {
            lock (gate)
            {
                zones.Clear();
                aliases.Clear();
            }
        }

        /// <summary>Registered zones, starting with the global one.</summary>
        public static List<WeatherZone> Zones()
        {
            lock (gate)
            {
                var list = new List<WeatherZone>(zones.Count + 1) { new WeatherZone(WeatherRules.GlobalZone, WeatherChain.Biomes.Meadow) };
                foreach (var pair in zones) list.Add(new WeatherZone(pair.Key, pair.Value));
                return list;
            }
        }

        /// <summary>Biome of a registered zone (meadow if it does not exist).</summary>
        public static string BiomeOf(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return WeatherChain.Biomes.Meadow;
            lock (gate) return zones.TryGetValue(zone, out var biome) ? biome : WeatherChain.Biomes.Meadow;
        }

        /// <summary>Zone whose weather applies to a world zone (alias → its zone; unknown → global).</summary>
        public static string WeatherZoneOf(string worldZone)
        {
            if (string.IsNullOrEmpty(worldZone)) return WeatherRules.GlobalZone;
            lock (gate)
            {
                if (aliases.TryGetValue(worldZone, out var target)) return target;
                if (zones.ContainsKey(worldZone)) return worldZone;
            }
            return WeatherRules.GlobalZone;
        }

        /// <summary>Weather slot of the given instant (ms UTC).</summary>
        public static long Slot(long instantMs) => (long)Math.Floor(instantMs / (double)SlotMs);

        /// <summary>Instant (ms) at which the transition to the next type starts (TransitionSeconds before the end of the slot).</summary>
        public static long ChangeAtMs(long slot) => (slot + 1) * SlotMs - (long)(WeatherRules.TransitionSeconds * 1000.0);

        /// <summary>Weather of a registered zone (or of the global one) at the given instant.</summary>
        public static WeatherState State(string zone, long instantMs) => State(zone, BiomeOf(zone), instantMs);

        /// <summary>Weather of a zone according to its biome at the given instant (an active forced weather wins).</summary>
        public static WeatherState State(string zone, string biome, long instantMs)
        {
            zone ??= WeatherRules.GlobalZone;
            int seed = Seed;
            string b = WeatherChain.Normalize(biome);
            long slot = Slot(instantMs);
            WeatherType type = TypeInSlot(zone, b, slot, seed);
            if (TryGetForced(zone, instantMs, out var forcedType)) type = forcedType;
            WeatherType next = TypeInSlot(zone, b, slot + 1, seed);
            if (TryGetForced(zone, instantMs + SlotMs, out var forcedNext)) next = forcedNext;
            return new WeatherState
            {
                Zone = zone,
                Biome = b,
                Type = type,
                Intensity = IntensityOf(type, Chance(seed, slot, zone)),
                Next = next,
                NextIntensity = IntensityOf(next, Chance(seed, slot + 1, zone)),
                ChangeAtMs = ChangeAtMs(slot),
                EndMs = (slot + 1) * SlotMs,
                Slot = slot,
            };
        }

        /// <summary>State of the given zones; if the list is null or empty, of the registered ones. The global zone is always included.</summary>
        public static List<WeatherState> States(IReadOnlyList<WeatherZone> list, long instantMs)
        {
            if (list == null || list.Count == 0) list = Zones();
            var result = new List<WeatherState>(list.Count + 1);
            bool hasGlobal = false;
            for (int i = 0; i < list.Count; i++)
            {
                WeatherZone zone = list[i];
                if (zone == null) continue;
                if (string.Equals(zone.Zone ?? "", WeatherRules.GlobalZone, StringComparison.Ordinal)) hasGlobal = true;
                result.Add(State(zone.Zone, zone.Biome, instantMs));
            }
            if (!hasGlobal) result.Insert(0, State(WeatherRules.GlobalZone, WeatherChain.Biomes.Meadow, instantMs));
            return result;
        }

        /// <summary>Weather type of the zone in a given slot (deterministic; ignores forced weather).</summary>
        public static WeatherType TypeInSlot(string zone, string biome, long slot, int seed)
        {
            WeatherType type = Compute(zone, biome, slot, seed);
            // The moving anchor can create two consecutive wet slots at its boundary.
            if (IsPrecipitation(type) && IsPrecipitation(Compute(zone, biome, slot - 1, seed)))
                return WeatherType.Cloudy;
            return type;
        }

        /// <summary>Whether the type is rain, storm or snow.</summary>
        public static bool IsPrecipitation(WeatherType type) =>
            type == WeatherType.Rain || type == WeatherType.Storm || type == WeatherType.Snow;

        /// <summary>Whether there is an active forced weather for the zone at that instant.</summary>
        public static bool IsForced(string zone, long instantMs) => TryGetForced(zone, instantMs, out _);

        /// <summary>Forces the weather of a zone until the given instant; allZones = true also forces the global zone and every other one.</summary>
        public static void Force(string zone, WeatherType type, long untilMs, bool allZones = false)
        {
            lock (gate)
            {
                if (allZones)
                {
                    forced.Clear();
                    forced[AllZones] = new ForcedWeather { Type = type, UntilMs = untilMs };
                }
                else forced[zone ?? WeatherRules.GlobalZone] = new ForcedWeather { Type = type, UntilMs = untilMs };
            }
        }

        /// <summary>Removes every forced weather.</summary>
        public static void ClearForced()
        {
            lock (gate) forced.Clear();
        }

        /// <summary>Intensity 0..1 of the type (0 = clear, 1 = storm), modulated by the randomness of the slot.</summary>
        public static float IntensityOf(WeatherType type, double luck)
        {
            double s = Math.Max(0.0, Math.Min(1.0, luck));
            switch (type)
            {
                case WeatherType.Cloudy: return (float)(0.35 * (0.85 + 0.15 * s));
                case WeatherType.Rain: return (float)(0.45 + 0.35 * s);
                case WeatherType.Storm: return (float)(0.75 + 0.25 * s);
                case WeatherType.Fog: return (float)(0.35 + 0.4 * s);
                case WeatherType.Snow: return (float)(0.4 + 0.45 * s);
                default: return 0f;
            }
        }

        // Slot T: slot 0 = anchor; after that it walks back to the anchor (T < Depth) or to T - Depth.
        private static WeatherType Compute(string zone, string biome, long slot, int seed)
        {
            string b = WeatherChain.Normalize(biome);
            if (slot <= 0) return AnchorType;
            long baseSlot = Math.Max(0L, slot - Depth);
            WeatherType type = baseSlot == 0 ? AnchorType : TypeAtBase(zone, b, baseSlot, seed);
            for (long step = baseSlot; step < slot; step++) type = Step(zone, b, step, type, seed);
            return type;
        }

        // Start of the walk (only slots >= Depth): table row chosen by hash and destination from the randomness.
        private static WeatherType TypeAtBase(string zone, string biome, long slot, int seed)
        {
            int[][] table = WeatherChain.Table(biome, SlotHour(slot));
            int row = (int)(Deterministic.Hash(zone + "|" + slot.ToString(CultureInfo.InvariantCulture)) & 0x7FFFFFFF) % table.Length;
            WeatherType type = WeatherChain.Pick(table[row], (int)Math.Floor(Chance(seed, slot, zone) * 100.0));
            return WeatherChain.IsAllowed(biome, type) ? type : AnchorType;
        }

        // One Markov step: type of slot `from` → type of slot `from + 1`.
        private static WeatherType Step(string zone, string biome, long from, WeatherType current, int seed)
        {
            int[][] table = WeatherChain.Table(biome, SlotHour(from + 1));
            int row = (int)current;
            if (row < 0 || row >= table.Length) row = (int)AnchorType;
            WeatherType next = WeatherChain.Pick(table[row], (int)Math.Floor(Chance(seed, from, zone) * 100.0));
            return WeatherChain.IsAllowed(biome, next) ? next : current;
        }

        private static double SlotHour(long slot) => WorldClock.GameHour(slot * SlotMs);

        private static double Chance(int seed, long slot, string zone) =>
            ((Deterministic.Mix(Deterministic.Mix(seed ^ (int)slot) ^ Deterministic.Hash(zone)) & 0xFFFF) / 65536.0);

        private static bool TryGetForced(string zone, long instantMs, out WeatherType type)
        {
            lock (gate)
            {
                if (forced.TryGetValue(zone ?? WeatherRules.GlobalZone, out var f) && instantMs < f.UntilMs) { type = f.Type; return true; }
                if (forced.TryGetValue(AllZones, out var all) && instantMs < all.UntilMs) { type = all.Type; return true; }
            }
            type = WeatherType.Clear;
            return false;
        }
    }

    /// <summary>Computed weather of a zone at an instant. This is what you send over the network for an authoritative server.</summary>
    [Serializable]
    public struct WeatherState
    {
        public string Zone;
        public WeatherType Type;
        public float Intensity;
        public WeatherType Next;
        public float NextIntensity;
        /// <summary>Instant (ms UTC) at which the transition towards Next starts.</summary>
        public long ChangeAtMs;
        /// <summary>Instant (ms UTC) at which the current slot ends.</summary>
        public long EndMs;
        public string Biome;
        public long Slot;

        /// <summary>Fixed weather with no transition (for example for a preview or a manual mode).</summary>
        public static WeatherState Fixed(WeatherType type, float intensity, string zone = WeatherRules.GlobalZone) => new WeatherState
        {
            Zone = zone,
            Type = type,
            Intensity = intensity,
            Next = type,
            NextIntensity = intensity,
            ChangeAtMs = long.MaxValue,
            EndMs = long.MaxValue,
            Biome = WeatherChain.Biomes.Meadow,
        };
    }

    /// <summary>A zone with its weather biome (e.g. "north_forest" → "forest").</summary>
    public sealed class WeatherZone
    {
        public string Zone;
        public string Biome;
        public WeatherZone(string zone, string biome) { Zone = zone; Biome = biome; }
    }
}
