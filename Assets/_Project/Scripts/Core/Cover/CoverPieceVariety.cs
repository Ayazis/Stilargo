using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Cover
{
    /// <summary>
    /// Varies the cover objects along a street: neighbours differ, and each is turned and tilted a little. A point
    /// always gets the same look, and the turn stays small, so every piece still shows which way it covers.
    /// </summary>
    public sealed class CoverPieceVariety
    {
        private const float MaxTurnDegrees = 7f;
        private const float MaxTiltDegrees = 4f;
        private const float HalfTurnDegrees = 180f;
        private const float SeedStepsPerMetre = 10f;
        private const int SeedXPrime = 73856093;
        private const int SeedZPrime = 19349663;

        private readonly int _variantCount;

        public CoverPieceVariety(int variantCount)
        {
            if (variantCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(variantCount), variantCount, "At least one cover model is needed.");
            }

            _variantCount = variantCount;
        }

        public IReadOnlyList<CoverPieceLook> LooksFor(IReadOnlyList<CoverPoint> points)
        {
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            var looks = new CoverPieceLook[points.Count];
            int previous = -1;
            for (int index = 0; index < points.Count; index++)
            {
                looks[index] = LookAt(points[index].Position, previous);
                previous = looks[index].Variant;
            }

            return looks;
        }

        private CoverPieceLook LookAt(Vector3 position, int previousVariant)
        {
            var random = new Random(SeedOf(position));
            int variant = random.Next(_variantCount);
            if (variant == previousVariant)
            {
                variant = (variant + 1) % _variantCount;
            }

            float side = random.Next(2) * HalfTurnDegrees;
            return new CoverPieceLook(variant, side + Spread(random, MaxTurnDegrees), Spread(random, MaxTiltDegrees));
        }

        private static int SeedOf(Vector3 position)
        {
            int x = (int)Math.Round(position.X * SeedStepsPerMetre);
            int z = (int)Math.Round(position.Z * SeedStepsPerMetre);
            return unchecked((x * SeedXPrime) ^ (z * SeedZPrime));
        }

        private static float Spread(Random random, float max)
        {
            return (float)((random.NextDouble() * 2d) - 1d) * max;
        }
    }
}
