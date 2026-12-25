using System;

namespace Stilargo.Core.Water
{
    /// <summary>
    /// How high the wind keeps each wave of a <see cref="WaveGrid"/>: most of all those of one length, running along the
    /// water, with longer, shorter and slanting ones mixed in so that no pattern repeats.
    /// </summary>
    public static class WindWaves
    {
        // By convention a sea's height is four times the deviation of its surface from the mean.
        private const float DeviationsPerHeight = 4f;

        // How far lengths spread round the main one, as a power of e.
        private const float LengthSpread = 0.6f;

        // What waves running straight across the water get, against those along it.
        private const float CrosswiseShare = 0.12f;

        /// <summary>
        /// The deviation of the real and of the imaginary part of every wave, as <c>WaterWaves.compute</c> scales them:
        /// row by row (waves across the water), each from the longest wave along it to the shortest.
        /// </summary>
        public static float[] DeviationsFor(WaveGrid grid, float heightMetres, float lengthMetres)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            int half = grid.CellsAlong / 2;
            var deviations = new float[(half + 1) * grid.CellsAcross];
            double total = 0d;
            for (int across = 0; across < grid.CellsAcross; across++)
            {
                // The first and the last wave along the line have no partner running the other way; the wind skips them.
                for (int along = 1; along < half; along++)
                {
                    float energy = EnergyOf(grid, (along, across), lengthMetres);
                    deviations[(across * (half + 1)) + along] = energy;
                    // Each stands for itself and the one mirrored along the line.
                    total += 2d * energy;
                }
            }

            float deviation = heightMetres / DeviationsPerHeight;
            float cells = (float)grid.CellsAlong * grid.CellsAcross;
            for (int index = 0; index < deviations.Length; index++)
            {
                // A cosine wave across the water counts twice in the transform, an even one along it once.
                float weight = index <= half ? 1f : 2f;
                double share = deviations[index] / total / weight;
                deviations[index] = deviation * cells * (float)Math.Sqrt(share / 2d);
            }

            return deviations;
        }

        private static float EnergyOf(WaveGrid grid, (int Along, int Across) wave, float lengthMetres)
        {
            float along = 2f * MathF.PI * wave.Along / grid.LengthMetres;
            float across = MathF.PI * wave.Across / grid.Water.Depth;
            float squared = (along * along) + (across * across);
            float fromMain = MathF.Log(MathF.Sqrt(squared) * lengthMetres / (2f * MathF.PI)) / LengthSpread;
            float lengthwise = along * along / squared;
            return MathF.Exp(-fromMain * fromMain) / squared * (CrosswiseShare + ((1f - CrosswiseShare) * lengthwise));
        }
    }
}
