using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Soft random patches from 0 to 1 that repeat without a seam, in up to three directions.</summary>
    internal sealed class TileableNoise
    {
        private const int Octaves = 3;
        private const float OctaveWeight = 0.5f;

        private readonly int _cells;
        private readonly System.Random _random;
        private readonly float[][] _corners = new float[Octaves][];

        /// <param name="cells">Patches side by side before the pattern repeats.</param>
        public TileableNoise(int cells, int seed)
        {
            _cells = cells;
            _random = new System.Random(seed);
            for (int octave = 0; octave < Octaves; octave++)
            {
                int side = cells << octave;
                _corners[octave] = new float[side * side * side];
                for (int index = 0; index < _corners[octave].Length; index++)
                {
                    _corners[octave][index] = (float)_random.NextDouble();
                }
            }
        }

        /// <param name="point">Each part from 0 to 1 is one repeat.</param>
        public float At(Vector3 point)
        {
            float sum = 0f;
            float weights = 0f;
            float weight = 1f;
            for (int octave = 0; octave < Octaves; octave++)
            {
                sum += weight * Smooth(_corners[octave], _cells << octave, point);
                weights += weight;
                weight *= OctaveWeight;
            }

            return sum / weights;
        }

        private static float Smooth(float[] corners, int side, Vector3 point)
        {
            Vector3 scaled = point * side;
            var cell = new Vector3Int(Mathf.FloorToInt(scaled.x), Mathf.FloorToInt(scaled.y), Mathf.FloorToInt(scaled.z));
            float x = Mathf.SmoothStep(0f, 1f, scaled.x - cell.x);
            float y = Mathf.SmoothStep(0f, 1f, scaled.y - cell.y);
            float z = Mathf.SmoothStep(0f, 1f, scaled.z - cell.z);
            float Corner(int right, int up, int far)
            {
                int column = (cell.x + right) % side;
                int row = (cell.y + up) % side;
                int layer = (cell.z + far) % side;
                return corners[(((layer * side) + row) * side) + column];
            }

            float near = Mathf.Lerp(Mathf.Lerp(Corner(0, 0, 0), Corner(1, 0, 0), x), Mathf.Lerp(Corner(0, 1, 0), Corner(1, 1, 0), x), y);
            float distant = Mathf.Lerp(Mathf.Lerp(Corner(0, 0, 1), Corner(1, 0, 1), x), Mathf.Lerp(Corner(0, 1, 1), Corner(1, 1, 1), x), y);
            return Mathf.Lerp(near, distant, z);
        }
    }
}
