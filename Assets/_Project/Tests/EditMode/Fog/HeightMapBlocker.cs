using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    /// <summary>A blocker read from a plain height array; cells outside it are open ground.</summary>
    public sealed class HeightMapBlocker : ISightBlocker
    {
        private readonly float[,] _heights;

        public HeightMapBlocker(float[,] heights)
        {
            _heights = heights;
        }

        public float ObstacleHeightAt(int cellX, int cellY)
        {
            bool isInside = cellX >= 0 && cellX < _heights.GetLength(0) && cellY >= 0 && cellY < _heights.GetLength(1);
            return isInside ? _heights[cellX, cellY] : 0f;
        }
    }
}
