using System;
using System.Numerics;

namespace Stilargo.Core.Fog
{
    /// <summary>Feathers the rendered mask in two passes before bilinear sampling by the overlay.</summary>
    public sealed class FogMaskFeather
    {
        private const int Radius = 4;
        private const float WeightSum = (Radius + 1) * (Radius + 1);
        private readonly int _width;
        private readonly int _height;
        private readonly Vector4[] _scratch;

        public FogMaskFeather(int width, int height)
        {
            _width = width;
            _height = height;
            _scratch = new Vector4[width * height];
        }

        public void Apply(Vector4[] pixels)
        {
            FilterRowsAndTranspose(pixels, _scratch, _width);
            FilterRowsAndTranspose(_scratch, pixels, _height);
        }

        // Transposing after each pass lets the same one-dimensional filter cover both axes.
        private static void FilterRowsAndTranspose(Vector4[] source, Vector4[] destination, int width)
        {
            int height = source.Length / width;
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    Vector4 sum = Vector4.Zero;
                    for (int offset = -Radius; offset <= Radius; offset++)
                    {
                        int sample = Math.Clamp(x + offset, 0, width - 1);
                        sum += source[row + sample] * (Radius + 1 - Math.Abs(offset));
                    }

                    destination[x * height + y] = sum / WeightSum;
                }
            }
        }
    }
}
