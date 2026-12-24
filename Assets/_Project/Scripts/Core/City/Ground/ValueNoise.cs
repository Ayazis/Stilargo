using System;

namespace Stilargo.Core.City.Ground
{
    /// <summary>Smooth random hills between 0 and 1 over the plane; the same seed always gives the same hills.</summary>
    internal sealed class ValueNoise
    {
        private const int XPrime = 374761393;
        private const int ZPrime = 668265263;
        private const int MixPrime = 1274126177;
        private const int MixShift = 13;

        private readonly int _seed;
        private readonly float _sizeMetres;

        public ValueNoise(int seed, float sizeMetres)
        {
            _seed = seed;
            _sizeMetres = sizeMetres;
        }

        public float At(float x, float z)
        {
            float scaledX = x / _sizeMetres;
            float scaledZ = z / _sizeMetres;
            int cellX = (int)Math.Floor(scaledX);
            int cellZ = (int)Math.Floor(scaledZ);
            float shareX = Smooth(scaledX - cellX);
            float shareZ = Smooth(scaledZ - cellZ);
            float south = Lerp(Corner(cellX, cellZ), Corner(cellX + 1, cellZ), shareX);
            float north = Lerp(Corner(cellX, cellZ + 1), Corner(cellX + 1, cellZ + 1), shareX);
            return Lerp(south, north, shareZ);
        }

        private float Corner(int x, int z)
        {
            unchecked
            {
                int hash = _seed + (x * XPrime) + (z * ZPrime);
                hash = (hash ^ (int)((uint)hash >> MixShift)) * MixPrime;
                hash ^= (int)((uint)hash >> MixShift);
                return (hash & 0xffff) / 65535f;
            }
        }

        private static float Smooth(float share)
        {
            return share * share * (3f - (2f * share));
        }

        private static float Lerp(float from, float to, float share)
        {
            return from + ((to - from) * share);
        }
    }
}
