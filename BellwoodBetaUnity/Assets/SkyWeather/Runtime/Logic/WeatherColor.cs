using System;

namespace SkyWeather
{
    /// <summary>
    /// Plain C# RGBA color with no UnityEngine dependency.
    /// </summary>
    public readonly struct WeatherColor : IEquatable<WeatherColor>
    {
        public readonly float R;
        public readonly float G;
        public readonly float B;
        public readonly float A;

        public WeatherColor(float r, float g, float b, float a = 1f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static readonly WeatherColor Black = new WeatherColor(0f, 0f, 0f, 1f);
        public static readonly WeatherColor White = new WeatherColor(1f, 1f, 1f, 1f);
        public static readonly WeatherColor Transparent = new WeatherColor(0f, 0f, 0f, 0f);

        public bool IsValid => !float.IsNaN(R) && !float.IsInfinity(R) &&
                               !float.IsNaN(G) && !float.IsInfinity(G) &&
                               !float.IsNaN(B) && !float.IsInfinity(B) &&
                               !float.IsNaN(A) && !float.IsInfinity(A);

        public WeatherColor Clamp01()
        {
            return new WeatherColor(
                Math.Max(0f, Math.Min(1f, R)),
                Math.Max(0f, Math.Min(1f, G)),
                Math.Max(0f, Math.Min(1f, B)),
                Math.Max(0f, Math.Min(1f, A)));
        }

        public static WeatherColor Lerp(WeatherColor a, WeatherColor b, float t)
        {
            float f = Math.Max(0f, Math.Min(1f, t));
            return new WeatherColor(
                a.R + (b.R - a.R) * f,
                a.G + (b.G - a.G) * f,
                a.B + (b.B - a.B) * f,
                a.A + (b.A - a.A) * f);
        }

        public static WeatherColor operator +(WeatherColor a, WeatherColor b) =>
            new WeatherColor(a.R + b.R, a.G + b.G, a.B + b.B, a.A + b.A);

        public static WeatherColor operator -(WeatherColor a, WeatherColor b) =>
            new WeatherColor(a.R - b.R, a.G - b.G, a.B - b.B, a.A - b.A);

        public static WeatherColor operator *(WeatherColor a, float scalar) =>
            new WeatherColor(a.R * scalar, a.G * scalar, a.B * scalar, a.A * scalar);

        public static WeatherColor operator *(float scalar, WeatherColor a) =>
            new WeatherColor(a.R * scalar, a.G * scalar, a.B * scalar, a.A * scalar);

        public static WeatherColor operator *(WeatherColor a, WeatherColor b) =>
            new WeatherColor(a.R * b.R, a.G * b.G, a.B * b.B, a.A * b.A);

        public bool Equals(WeatherColor other) =>
            Math.Abs(R - other.R) < 1e-5f &&
            Math.Abs(G - other.G) < 1e-5f &&
            Math.Abs(B - other.B) < 1e-5f &&
            Math.Abs(A - other.A) < 1e-5f;

        public override bool Equals(object obj) => obj is WeatherColor other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(R, G, B, A);

        public override string ToString() => $"RGBA({R:F3}, {G:F3}, {B:F3}, {A:F3})";
    }
}
