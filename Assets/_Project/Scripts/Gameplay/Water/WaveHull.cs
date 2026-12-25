using System.Runtime.InteropServices;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>The outline of something afloat; laid out like <c>Body</c> in <c>WaterWaves.compute</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct WaveHull
    {
        public const int Bytes = 8 * sizeof(float);

        // Firm enough for waves to break on a hull, loose enough for it to push the water ahead of it.
        private const float DefaultGripPerSecond = 7f;

        public readonly Vector2 Place;
        public readonly Vector2 Heading;
        public readonly Vector2 HalfSizeMetres;
        public readonly float DraughtMetres;
        public readonly float GripPerSecond;

        /// <param name="place">Metres from the water's south-west corner.</param>
        public WaveHull(Vector2 place, Vector2 heading, (Vector2 HalfSize, float Draught) hull)
        {
            Place = place;
            Heading = heading;
            HalfSizeMetres = hull.HalfSize;
            DraughtMetres = hull.Draught;
            GripPerSecond = DefaultGripPerSecond;
        }
    }
}
