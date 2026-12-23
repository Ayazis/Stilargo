using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Turns and sizes each tree by where it stands, so copies of one model don't look alike side by side. The same spot
    /// always gets the same tree.
    /// </summary>
    public sealed class TreeVariation
    {
        private const float FullTurnDegrees = 360f;

        // Two trees closer together than this may look the same; none stand that close.
        private const float StepsPerMetre = 10f;
        private const uint EastPrime = 73856093u;
        private const uint NorthPrime = 19349663u;
        private const uint HeadingSalt = 83492791u;
        private const uint SizeSalt = 2971215073u;
        private const int MixShift = 15;
        private const uint MixFactor = 2246822519u;
        private const int FinalMixShift = 13;

        private readonly float _sizeVariation;

        public TreeVariation(VegetationSettings settings)
        {
            _sizeVariation = (settings ?? throw new ArgumentNullException(nameof(settings))).TreeSizeVariation;
        }

        /// <summary>The way the tree at this spot is turned, 0 to 360 degrees.</summary>
        public float HeadingDegrees(float eastMetres, float northMetres)
        {
            return FullTurnDegrees * Share(eastMetres, northMetres, HeadingSalt);
        }

        /// <summary>The tree's size relative to its model: 1, give or take the configured variation.</summary>
        public float Scale(float eastMetres, float northMetres)
        {
            float offset = (2f * Share(eastMetres, northMetres, SizeSalt)) - 1f;
            return 1f + (_sizeVariation * offset);
        }

        // A hash of the spot, spread evenly over 0 to 1.
        private static float Share(float eastMetres, float northMetres, uint salt)
        {
            unchecked
            {
                uint hash = ((uint)(int)Math.Round(eastMetres * StepsPerMetre) * EastPrime)
                    ^ ((uint)(int)Math.Round(northMetres * StepsPerMetre) * NorthPrime) ^ salt;
                hash = (hash ^ (hash >> MixShift)) * MixFactor;
                hash ^= hash >> FinalMixShift;
                return (float)(hash / (double)uint.MaxValue);
            }
        }
    }
}
