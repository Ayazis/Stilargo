using System;

namespace Stilargo.Core.Water
{
    /// <summary>The hole something punches into the water, which collapses into rings, and the drops it throws up.</summary>
    public sealed class SplashSettings
    {
        private const int MaxDroplets = 200;

        public SplashSettings(float radiusMetres, float depthMetres)
        {
            RadiusMetres = Positive(radiusMetres, nameof(radiusMetres));
            DepthMetres = Positive(depthMetres, nameof(depthMetres));
        }

        public float RadiusMetres { get; }

        /// <summary>How deep the hole is at first; the rings start about as high.</summary>
        public float DepthMetres { get; }

        public int Droplets { get; private set; }

        /// <summary>Speed of the fastest drops.</summary>
        public float SpraySpeedMetresPerSecond { get; private set; } = 1f;

        public SplashSettings WithSpray(int droplets, float speedMetresPerSecond)
        {
            if (droplets < 0 || droplets > MaxDroplets)
            {
                throw new ArgumentOutOfRangeException(nameof(droplets), droplets, $"Must be between 0 and {MaxDroplets}.");
            }

            Droplets = droplets;
            SpraySpeedMetresPerSecond = Positive(speedMetresPerSecond, nameof(speedMetresPerSecond));
            return this;
        }

        private static float Positive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}
