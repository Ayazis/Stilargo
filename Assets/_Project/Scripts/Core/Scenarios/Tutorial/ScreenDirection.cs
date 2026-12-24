using System;
using System.Globalization;
using System.Numerics;

namespace Stilargo.Core.Scenarios.Tutorial
{
    /// <summary>Says where a place lies as the player sees it, since the camera can be turned any way.</summary>
    public static class ScreenDirection
    {
        private const float DegreesPerSector = 45f;
        private const float FullTurnDegrees = 360f;

        // Steps this big keep the number from flickering while the soldier walks.
        private const float MetresPerStep = 5f;

        // Clockwise from straight up the screen.
        private static readonly string[] Sectors =
        {
            "at the top", "at the top right", "on the right", "at the bottom right",
            "at the bottom", "at the bottom left", "on the left", "at the top left",
        };

        /// <param name="cameraYawDegrees">The way the camera looks: 0 is along Z, 90 along X.</param>
        public static string Describe(Vector3 from, Vector3 to, float cameraYawDegrees)
        {
            var way = new Vector2(to.X - from.X, to.Z - from.Z);
            float bearing = (MathF.Atan2(way.X, way.Y) * 180f / MathF.PI) - cameraYawDegrees;
            float turned = ((bearing % FullTurnDegrees) + FullTurnDegrees) % FullTurnDegrees;
            int sector = (int)MathF.Round(turned / DegreesPerSector) % Sectors.Length;
            return string.Format(CultureInfo.InvariantCulture, "{0:0} m away, {1} of your screen", MathF.Max(MetresPerStep, MathF.Round(way.Length() / MetresPerStep) * MetresPerStep), Sectors[sector]);
        }
    }
}
