using System;
using System.Globalization;
using System.Numerics;

namespace Stilargo.Core.Hud
{
    /// <summary>Says how far and which way a place lies by the compass, where north is along Z.</summary>
    public static class CompassDirection
    {
        private const float DegreesPerSector = 45f;
        private const float FullTurnDegrees = 360f;
        private const float MetresPerStep = 5f;

        // Clockwise from north.
        private static readonly string[] Sectors =
        {
            "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west",
        };

        /// <summary>E.g. "65 m north".</summary>
        public static string Describe(Vector3 from, Vector3 to)
        {
            var way = new Vector2(to.X - from.X, to.Z - from.Z);
            float bearing = MathF.Atan2(way.X, way.Y) * 180f / MathF.PI;
            float turned = (bearing + FullTurnDegrees) % FullTurnDegrees;
            int sector = (int)MathF.Round(turned / DegreesPerSector) % Sectors.Length;
            float metres = MathF.Max(MetresPerStep, MathF.Round(way.Length() / MetresPerStep) * MetresPerStep);
            return string.Format(CultureInfo.InvariantCulture, "{0:0} m {1}", metres, Sectors[sector]);
        }
    }
}
