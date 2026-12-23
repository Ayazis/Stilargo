namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Draws that look random but are always the same for the same place. System.HashCode differs from run to run, and the
    /// house must look the same every time.
    /// </summary>
    internal static class PlaceScatter
    {
        private const int Steps = 1024;

        /// <summary>A whole number, never negative.</summary>
        public static int Number(int first, int second)
        {
            unchecked
            {
                uint mixed = ((uint)first * 73856093u) ^ ((uint)second * 19349663u) ^ 0x9E3779B9u;
                mixed = (mixed ^ (mixed >> 15)) * 2246822519u;
                mixed = (mixed ^ (mixed >> 13)) * 3266489917u;
                return (int)((mixed ^ (mixed >> 16)) & 0xFFFFFFu);
            }
        }

        /// <summary>A share, from 0 up to 1.</summary>
        public static float Share(int first, int second)
        {
            return (Number(first, second) % Steps) / (float)Steps;
        }
    }
}
