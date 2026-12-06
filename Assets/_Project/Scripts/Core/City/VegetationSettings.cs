using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// How densely parks and gardens are planted, loaded from <c>Vegetation.json</c>. Sparse enough that streets,
    /// squares and lawns stay readable from the RTS camera instead of vanishing under one canopy. Street trees are
    /// spaced by <see cref="StreetLifeSettings.TreeSpacingCells"/> in <c>Town.json</c>.
    /// </summary>
    public sealed class VegetationSettings
    {
        public const float DefaultParkTreeSpacingMetres = 14f;
        public const float DefaultGardenSquareMetresPerTree = 120f;

        /// <summary>Distance between park trees; a plane tree's crown is about 10 m wide.</summary>
        public float ParkTreeSpacingMetres { get; private set; } = DefaultParkTreeSpacingMetres;

        /// <summary>Garden area per fruit tree; every garden gets at least one.</summary>
        public float GardenSquareMetresPerTree { get; private set; } = DefaultGardenSquareMetresPerTree;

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
