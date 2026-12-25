using System;

namespace Stilargo.Core.City.Growth
{
    /// <summary>The tall grass on everything that was once a lawn, field or verge, loaded from <c>Meadow.json</c>. Only for the eye: it hides nobody.</summary>
    public sealed class MeadowSettings
    {
        public const float DefaultTileSpacingMetres = 1.25f;
        public const float DefaultLeastGrass = 0.45f;
        public const float DefaultPathShare = 0.09f;
        public const float DefaultPathSpacingMetres = 34f;
        public const float DefaultMixedShare = 0.3f;
        public const float DefaultPropClearanceMetres = 0.9f;
        public const float DefaultHeightVariation = 0.35f;
        private const float MostHeightVariation = 0.8f;

        public bool IsEnabled { get; private set; } = true;

        /// <summary>Distance between the middles of the patches, which are about 1.6 m wide.</summary>
        public float TileSpacingMetres { get; private set; } = DefaultTileSpacingMetres;

        /// <summary>How green the ground must be, from 0 to 1, for tall grass to stand on it.</summary>
        public float LeastGrass { get; private set; } = DefaultLeastGrass;

        /// <summary>The share of the meadows that is trodden short in winding paths.</summary>
        public float PathShare { get; private set; } = DefaultPathShare;

        public float PathSpacingMetres { get; private set; } = DefaultPathSpacingMetres;

        /// <summary>The share with weeds and flowers between the grass.</summary>
        public float MixedShare { get; private set; } = DefaultMixedShare;

        /// <summary>Grass this close to an old thing stays short, so the thing still shows.</summary>
        public float PropClearanceMetres { get; private set; } = DefaultPropClearanceMetres;

        public float HeightVariation { get; private set; } = DefaultHeightVariation;

        public MeadowSettings Enabled(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public MeadowSettings Growing(float tileSpacingMetres, float leastGrass, float heightVariation)
        {
            TileSpacingMetres = RequirePositive(tileSpacingMetres, nameof(tileSpacingMetres));
            LeastGrass = RequireShare(leastGrass, 1f, nameof(leastGrass));
            HeightVariation = RequireShare(heightVariation, MostHeightVariation, nameof(heightVariation));
            return this;
        }

        public MeadowSettings WithPaths(float share, float spacingMetres)
        {
            PathShare = RequireShare(share, 1f, nameof(share));
            PathSpacingMetres = RequirePositive(spacingMetres, nameof(spacingMetres));
            return this;
        }

        public MeadowSettings Mixed(float share, float propClearanceMetres)
        {
            MixedShare = RequireShare(share, 1f, nameof(share));
            PropClearanceMetres = RequirePositive(propClearanceMetres, nameof(propClearanceMetres));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
        }

        private static float RequireShare(float value, float most, string name)
        {
            return value >= 0f && value <= most ? value : throw new ArgumentOutOfRangeException(name, value, $"Must be between 0 and {most}.");
        }
    }
}
