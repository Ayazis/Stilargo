using System;

namespace Stilargo.Core.Water
{
    /// <summary>How high the water stands at the four sides of something that floats, in metres above calm water.</summary>
    public readonly struct HullWater
    {
        private const float DegreesPerRadian = 180f / MathF.PI;
        private const int Sides = 4;

        public HullWater((float Bow, float Stern) ends, (float Port, float Starboard) sides, (float Length, float Beam) hull)
        {
            if (!(hull.Length > 0f) || !(hull.Beam > 0f))
            {
                throw new ArgumentException($"A hull needs a length and a beam, got {hull.Length} by {hull.Beam}.", nameof(hull));
            }

            LevelMetres = (ends.Bow + ends.Stern + sides.Port + sides.Starboard) / Sides;
            PitchDegrees = MathF.Atan((ends.Bow - ends.Stern) / hull.Length) * DegreesPerRadian;
            RollDegrees = MathF.Atan((sides.Port - sides.Starboard) / hull.Beam) * DegreesPerRadian;
        }

        public float LevelMetres { get; }

        /// <summary>Above zero lifts the bow.</summary>
        public float PitchDegrees { get; }

        /// <summary>Above zero lifts the port side.</summary>
        public float RollDegrees { get; }
    }
}
