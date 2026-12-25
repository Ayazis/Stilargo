using System.Runtime.InteropServices;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>A hole punched into simulated water; laid out like <c>Splash</c> in <c>WaterWaves.compute</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct WaveSplash
    {
        public const int Bytes = 4 * sizeof(float);

        public readonly Vector2 Place;
        public readonly float RadiusMetres;
        public readonly float DepthMetres;

        /// <param name="place">Metres from the water's south-west corner.</param>
        public WaveSplash(Vector2 place, float radiusMetres, float depthMetres)
        {
            Place = place;
            RadiusMetres = radiusMetres;
            DepthMetres = depthMetres;
        }
    }
}
