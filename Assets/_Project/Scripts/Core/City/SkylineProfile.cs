using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// The height of the hill ring around the compass: a few overlapping waves of different lengths, so the skyline
    /// rolls without repeating visibly. Seeded, so a town keeps its hills.
    /// </summary>
    public sealed class SkylineProfile
    {
        private const int WaveCount = 4;
        private const float FullTurn = (float)(Math.PI * 2.0);
        private const float LowestShare = 0.25f;

        private readonly float _maxHeight;
        private readonly int[] _cycles = new int[WaveCount];
        private readonly float[] _phases = new float[WaveCount];
        private readonly float[] _weights = new float[WaveCount];

        public SkylineProfile(float maxHeightMetres, int seed)
        {
            if (!(maxHeightMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(maxHeightMetres), maxHeightMetres, "Must be positive.");
            }

            _maxHeight = maxHeightMetres;
            var random = new Random(seed);
            float total = 0f;
            for (int i = 0; i < WaveCount; i++)
            {
                _cycles[i] = 2 + (i * 3) + random.Next(3);
                _phases[i] = (float)random.NextDouble();
                _weights[i] = 1f / (i + 1);
                total += _weights[i];
            }

            for (int i = 0; i < WaveCount; i++)
            {
                _weights[i] /= total;
            }
        }

        /// <summary>Ridge height at <paramref name="turn"/> around the ring (0–1 is one full turn); always above zero.</summary>
        public float HeightAt(float turn)
        {
            float wave = 0f;
            for (int i = 0; i < WaveCount; i++)
            {
                wave += _weights[i] * (0.5f + (0.5f * (float)Math.Sin(FullTurn * ((turn * _cycles[i]) + _phases[i]))));
            }

            return _maxHeight * (LowestShare + ((1f - LowestShare) * wave));
        }
    }
}
