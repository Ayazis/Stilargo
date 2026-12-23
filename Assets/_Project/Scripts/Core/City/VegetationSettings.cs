using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// How densely parks and gardens are planted and how much trees differ in size, loaded from <c>Vegetation.json</c>. Sparse enough that streets,
    /// squares and lawns stay readable from the RTS camera instead of vanishing under one canopy. Street trees are
    /// spaced by <see cref="StreetLifeSettings.TreeSpacingCells"/> in <c>Town.json</c>.
    /// </summary>
    public sealed class VegetationSettings
    {
        public const float DefaultParkTreeSpacingMetres = 14f;
        public const float DefaultGardenSquareMetresPerTree = 120f;

        public const float DefaultTreeSizeVariation = 0.12f;
        public const bool DefaultDoFieldsCastShadows = false;
        private const float MaxTreeSizeVariation = 0.5f;

        /// <summary>Distance between park trees; a plane tree's crown is about 10 m wide.</summary>
        public float ParkTreeSpacingMetres { get; private set; } = DefaultParkTreeSpacingMetres;

        /// <summary>Garden area per fruit tree; every garden gets at least one.</summary>
        public float GardenSquareMetresPerTree { get; private set; } = DefaultGardenSquareMetresPerTree;

        /// <summary>How much bigger or smaller than its model a tree may be, as a share (0.12 = up to 12 %).</summary>
        public float TreeSizeVariation { get; private set; } = DefaultTreeSizeVariation;

        /// <summary>
        /// Whether the crops on fields cast sun shadows. A field is thousands of alpha-cut stalks drawn into every shadow
        /// cascade: up to 2.7 ms a frame at 4K, more than all houses together.
        /// </summary>
        public bool DoFieldsCastShadows { get; private set; } = DefaultDoFieldsCastShadows;

        public VegetationSettings WithParkTreeSpacing(float metres)
        {
            ParkTreeSpacingMetres = RequirePositive(metres, nameof(metres));
            return this;
        }

        public VegetationSettings WithGardenTreeArea(float squareMetresPerTree)
        {
            GardenSquareMetresPerTree = RequirePositive(squareMetresPerTree, nameof(squareMetresPerTree));
            return this;
        }

        public VegetationSettings WithTreeSizeVariation(float share)
        {
            if (!(share >= 0f) || share > MaxTreeSizeVariation)
            {
                throw new ArgumentOutOfRangeException(nameof(share), share, $"Must be between 0 and {MaxTreeSizeVariation}.");
            }

            TreeSizeVariation = share;
            return this;
        }

        public VegetationSettings WithFieldShadows(bool doFieldsCastShadows)
        {
            DoFieldsCastShadows = doFieldsCastShadows;
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}
