using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Picks the house model for a plot: the variants whose frontage is closest to the plot's, then of those the ones
    /// closest in storeys, then one of the remaining by the plot's seed, so neighbours of the same size still differ.
    /// </summary>
    public static class HouseVariantPicker
    {
        public static int Pick(IReadOnlyList<HouseVariant> variants, HouseVariant plot, int seed)
        {
            if (variants == null)
            {
                throw new ArgumentNullException(nameof(variants));
            }

            if (variants.Count == 0)
            {
                throw new ArgumentException("There must be at least one variant.", nameof(variants));
            }

            List<int> indices = Enumerable.Range(0, variants.Count).ToList();
            float nearestFrontage = indices.Min(index => FrontageGap(variants[index], plot));
            indices = indices.Where(index => FrontageGap(variants[index], plot) <= nearestFrontage).ToList();
            int nearestStoreys = indices.Min(index => StoreyGap(variants[index], plot));
            indices = indices.Where(index => StoreyGap(variants[index], plot) == nearestStoreys).ToList();
            return indices[Wrap(seed, indices.Count)];
        }

        private static float FrontageGap(HouseVariant variant, HouseVariant plot)
        {
            return Math.Abs(variant.FrontageMetres - plot.FrontageMetres);
        }

        private static int StoreyGap(HouseVariant variant, HouseVariant plot)
        {
            return Math.Abs(variant.Storeys - plot.Storeys);
        }

        private static int Wrap(int seed, int count)
        {
            int index = seed % count;
            return index < 0 ? index + count : index;
        }
    }
}
