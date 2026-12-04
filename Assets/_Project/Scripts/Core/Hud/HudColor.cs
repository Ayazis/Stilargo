using System;
using System.Globalization;

namespace Stilargo.Core.Hud
{
    /// <summary>A HUD colour as 0–1 channels, read from a <c>#RRGGBB</c> or <c>#RRGGBBAA</c> string in <c>Hud.json</c>.</summary>
    public readonly struct HudColor : IEquatable<HudColor>
    {
        private const char HexPrefix = '#';
        private const int RgbDigits = 6;
        private const int RgbaDigits = 8;
        private const int DigitsPerChannel = 2;
        private const float ChannelMax = 255f;

        public HudColor(float r, float g, float b, float a)
        {
            R = RequireChannel(r, nameof(r));
            G = RequireChannel(g, nameof(g));
            B = RequireChannel(b, nameof(b));
            A = RequireChannel(a, nameof(a));
        }

        public float R { get; }

        public float G { get; }

        public float B { get; }

        public float A { get; }

        public static HudColor Parse(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex[0] != HexPrefix)
            {
                throw new ArgumentException($"Colour '{hex}' must start with '#', like #RRGGBB or #RRGGBBAA.", nameof(hex));
            }

            string digits = hex.Substring(1);
            if (digits.Length != RgbDigits && digits.Length != RgbaDigits)
            {
                throw new ArgumentException($"Colour '{hex}' must have 6 or 8 hex digits, like #RRGGBB or #RRGGBBAA.", nameof(hex));
            }

            float alpha = digits.Length == RgbaDigits ? Channel(hex, digits, 3) : 1f;
            return new HudColor(Channel(hex, digits, 0), Channel(hex, digits, 1), Channel(hex, digits, 2), alpha);
        }

        public bool Equals(HudColor other)
        {
            return R.Equals(other.R) && G.Equals(other.G) && B.Equals(other.B) && A.Equals(other.A);
        }

        public override bool Equals(object obj)
        {
            return obj is HudColor other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (R, G, B, A).GetHashCode();
        }

        private static float Channel(string hex, string digits, int index)
        {
            string pair = digits.Substring(index * DigitsPerChannel, DigitsPerChannel);
            if (!int.TryParse(pair, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int value))
            {
                throw new ArgumentException($"Colour '{hex}' has '{pair}', which is not a hex number.", nameof(hex));
            }

            return value / ChannelMax;
        }

        private static float RequireChannel(float value, string name)
        {
            if (!(value >= 0f) || value > 1f)
            {
                throw new ArgumentOutOfRangeException(name, value, "A colour channel must be between 0 and 1.");
            }

            return value;
        }
    }
}
