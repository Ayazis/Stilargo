using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>How damp and worn the town's walls, quays and paving look, loaded from <c>SurfaceWear.json</c>.</summary>
    public sealed class SurfaceWearSettings
    {
        public const float DefaultDampShare = 0.9f;
        public const float DefaultPuddleShift = 0f;
        public const float DefaultPuddleSmoothness = 0.9f;
        public const float DefaultPavingBrightness = 1f;
        public const float MaxPuddleShift = 0.5f;
        public const float MaxPavingBrightness = 3f;

        public SurfaceWearSettings(float dampShare, float pavingBrightness)
        {
            DampShare = Require(dampShare, 0f, 1f, nameof(dampShare));
            PavingBrightness = Require(pavingBrightness, 0f, MaxPavingBrightness, nameof(pavingBrightness));
        }

        public static SurfaceWearSettings Default => new SurfaceWearSettings(DefaultDampShare, DefaultPavingBrightness);

        /// <summary>Damp at wall feet, moss on quays and the wet band above the water (0 = none).</summary>
        public float DampShare { get; }

        /// <summary>Brightens or darkens the paving scans (1 = as scanned).</summary>
        public float PavingBrightness { get; }

        /// <summary>Above 0 more of the streets stand in water, below 0 less; -0.5 dries them up.</summary>
        public float PuddleShift { get; private set; } = DefaultPuddleShift;

        /// <summary>How sharply puddles mirror (0–1).</summary>
        public float PuddleSmoothness { get; private set; } = DefaultPuddleSmoothness;

        public SurfaceWearSettings WithPuddles(float shift, float smoothness)
        {
            PuddleShift = Require(shift, -MaxPuddleShift, MaxPuddleShift, nameof(shift));
            PuddleSmoothness = Require(smoothness, 0f, 1f, nameof(smoothness));
            return this;
        }

        private static float Require(float value, float min, float max, string name)
        {
            if (!(value >= min) || value > max)
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be between {min} and {max}.");
            }

            return value;
        }
    }
}
