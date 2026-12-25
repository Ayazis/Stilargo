using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>What moves in the air of the overgrown town: falling leaves, moths round the lamps and a flock of birds. Loaded from <c>AirLife.json</c>.</summary>
    public sealed class AirLifeSettings
    {
        public const float DefaultLeavesPerSecond = 9f;
        public const float DefaultLeafAreaMetres = 45f;
        public const int DefaultMothsPerLamp = 7;
        public const int DefaultBirds = 11;
        public const float DefaultBirdHeightMetres = 19f;
        public const float DefaultBirdCircleMetres = 34f;
        public const float DefaultBirdMetresPerSecond = 8f;
        private const int MostCreatures = 100;

        public bool IsEnabled { get; private set; } = true;

        public float LeavesPerSecond { get; private set; } = DefaultLeavesPerSecond;

        /// <summary>Leaves fall in a square this wide round the middle of the picture.</summary>
        public float LeafAreaMetres { get; private set; } = DefaultLeafAreaMetres;

        public int MothsPerLamp { get; private set; } = DefaultMothsPerLamp;

        public int Birds { get; private set; } = DefaultBirds;

        public float BirdHeightMetres { get; private set; } = DefaultBirdHeightMetres;

        /// <summary>Radius of the circle the flock flies.</summary>
        public float BirdCircleMetres { get; private set; } = DefaultBirdCircleMetres;

        public float BirdMetresPerSecond { get; private set; } = DefaultBirdMetresPerSecond;

        public AirLifeSettings Enabled(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public AirLifeSettings WithLeaves(float perSecond, float areaMetres)
        {
            LightingPreset.RequireNonNegative(perSecond, nameof(perSecond));
            LeavesPerSecond = perSecond;
            LeafAreaMetres = RequirePositive(areaMetres, nameof(areaMetres));
            return this;
        }

        public AirLifeSettings WithMoths(int perLamp)
        {
            MothsPerLamp = RequireCount(perLamp, nameof(perLamp));
            return this;
        }

        public AirLifeSettings WithBirds(int count, float heightMetres, float circleMetres)
        {
            Birds = RequireCount(count, nameof(count));
            BirdHeightMetres = RequirePositive(heightMetres, nameof(heightMetres));
            BirdCircleMetres = RequirePositive(circleMetres, nameof(circleMetres));
            return this;
        }

        private static int RequireCount(int count, string name)
        {
            return count >= 0 && count <= MostCreatures ? count : throw new ArgumentOutOfRangeException(name, count, $"Must be between 0 and {MostCreatures}.");
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
        }
    }
}
