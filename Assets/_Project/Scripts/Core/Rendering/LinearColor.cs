using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>An opaque colour in linear space (0–1 per channel), as HDRP's lighting and water settings expect.</summary>
    public readonly struct LinearColor : IEquatable<LinearColor>
    {
        public LinearColor(float r, float g, float b)
        {
            R = RequireChannel(r, nameof(r));
            G = RequireChannel(g, nameof(g));
            B = RequireChannel(b, nameof(b));
        }

        public float R { get; }

        public float G { get; }

        public float B { get; }

        public bool Equals(LinearColor other)
        {
            return R.Equals(other.R) && G.Equals(other.G) && B.Equals(other.B);
        }

        public override bool Equals(object obj)
        {
            return obj is LinearColor other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (R, G, B).GetHashCode();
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
