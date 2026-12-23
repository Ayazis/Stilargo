using System;
using System.Collections.Generic;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// Traces lines of sight across a fog grid. The obstacles are read from the blocker once and kept per cell index,
    /// as a level in the sorted list of distinct obstacle heights: an eye height then only matters through how many of
    /// those heights it clears, so a source whose eyes stay between the same two heights sees exactly the same cells.
    /// </summary>
    public sealed class SightLines
    {
        private readonly int _width;
        private readonly int _height;
        private readonly float[] _distinctHeights;
        private readonly int[] _levels;

        public SightLines(int width, int height, ISightBlocker blocker)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be positive.");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "Height must be positive.");
            }

            if (blocker == null)
            {
                throw new ArgumentNullException(nameof(blocker));
            }

            _width = width;
            _height = height;
            float[] heights = ReadHeights(blocker);
            _distinctHeights = DistinctSorted(heights);
            _levels = ToLevels(heights);
        }

        /// <summary>
        /// The eye level of <paramref name="eyeHeightMetres"/>: how many distinct obstacle heights stay below the eyes.
        /// An obstacle blocks the view when its level is at least the eye level.
        /// </summary>
        public int EyeLevelOf(float eyeHeightMetres)
        {
            int level = 0;
            while (level < _distinctHeights.Length && !(_distinctHeights[level] >= eyeHeightMetres))
            {
                level++;
            }

            return level;
        }

        /// <summary>Whether the obstacle on a cell blocks the view at an eye level.</summary>
        public bool IsBlocking(FogCell cell, int eyeLevel)
        {
            return IsBlocking(cell.X, cell.Y, eyeLevel);
        }

        // Steps cell by cell from the source to the target, skipping both ends: the source may stand on a roof and
        // the target may be a facade, and neither should hide itself. Once the line enters an obstacle it may only go
        // on through that same obstacle: seeing a building's facade shows its whole roof, as the camera looks down on
        // it, while open ground behind the building stays hidden.
        public bool IsClear(FogCell from, FogCell to, int eyeLevel)
        {
            int deltaX = to.X - from.X;
            int deltaY = to.Y - from.Y;
            int steps = Math.Max(Math.Abs(deltaX), Math.Abs(deltaY));
            var axisX = new RayAxis(deltaX, steps);
            var axisY = new RayAxis(deltaY, steps);
            bool isInsideObstacle = false;
            for (int step = 1; step < steps; step++)
            {
                bool blocks = IsBlocking(from.X + axisX.Next(), from.Y + axisY.Next(), eyeLevel);
                if (isInsideObstacle && !blocks)
                {
                    return false;
                }

                isInsideObstacle |= blocks;
            }

            return !isInsideObstacle || IsBlocking(to.X, to.Y, eyeLevel);
        }

        // Cells outside the grid never block, so a source standing off the map still sees in.
        private bool IsBlocking(int x, int y, int eyeLevel)
        {
            return x >= 0 && x < _width && y >= 0 && y < _height && _levels[(y * _width) + x] >= eyeLevel;
        }

        private float[] ReadHeights(ISightBlocker blocker)
        {
            var heights = new float[_width * _height];
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    heights[(y * _width) + x] = blocker.ObstacleHeightAt(x, y);
                }
            }

            return heights;
        }

        private static float[] DistinctSorted(float[] heights)
        {
            var distinct = new List<float>(new HashSet<float>(heights));
            distinct.Sort();
            return distinct.ToArray();
        }

        private int[] ToLevels(float[] heights)
        {
            var levels = new int[heights.Length];
            for (int i = 0; i < heights.Length; i++)
            {
                levels[i] = Array.BinarySearch(_distinctHeights, heights[i]);
            }

            return levels;
        }
    }
}
