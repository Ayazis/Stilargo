using System;
using System.Collections.Generic;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    /// <summary>
    /// The fog of war as it was computed before the speed-up: a line traced with <see cref="Math.Round(double)"/> for
    /// every cell of every source on every refresh. Tests compare <see cref="VisibilityGrid"/> with it cell by cell.
    /// </summary>
    public sealed class ReferenceFog
    {
        private readonly int _width;
        private readonly int _height;
        private readonly float _cellSize;
        private readonly ISightBlocker _blocker;
        private readonly VisibilityState[] _states;

        public ReferenceFog(int width, int height, float cellSize, ISightBlocker blocker)
        {
            _width = width;
            _height = height;
            _cellSize = cellSize;
            _blocker = blocker;
            _states = new VisibilityState[width * height];
        }

        public VisibilityState GetState(int x, int y)
        {
            return _states[(y * _width) + x];
        }

        public void Refresh(IEnumerable<IVisionSource> sources)
        {
            for (int i = 0; i < _states.Length; i++)
            {
                if (_states[i] == VisibilityState.Visible)
                {
                    _states[i] = VisibilityState.Explored;
                }
            }

            foreach (IVisionSource source in sources)
            {
                RevealAround(source);
            }
        }

        private void RevealAround(IVisionSource source)
        {
            float radius = source.VisionRadius;
            if (!(radius > 0f))
            {
                return;
            }

            WorldPoint center = source.Position;
            int sourceX = ToCell(center.X);
            int sourceY = ToCell(center.Z);
            int minX = Math.Max(0, ToCell(center.X - radius));
            int maxX = Math.Min(_width - 1, ToCell(center.X + radius));
            int minY = Math.Max(0, ToCell(center.Z - radius));
            int maxY = Math.Min(_height - 1, ToCell(center.Z + radius));
            float radiusSquared = radius * radius;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = ((x + 0.5f) * _cellSize) - center.X;
                    float dz = ((y + 0.5f) * _cellSize) - center.Z;
                    if ((dx * dx) + (dz * dz) <= radiusSquared
                        && HasLineOfSight(sourceX, sourceY, x, y, source.EyeHeightMetres))
                    {
                        _states[(y * _width) + x] = VisibilityState.Visible;
                    }
                }
            }
        }

        private bool HasLineOfSight(int fromX, int fromY, int toX, int toY, float eyeHeightMetres)
        {
            if (_blocker == null)
            {
                return true;
            }

            int deltaX = toX - fromX;
            int deltaY = toY - fromY;
            int steps = Math.Max(Math.Abs(deltaX), Math.Abs(deltaY));
            bool isInsideObstacle = false;
            for (int step = 1; step < steps; step++)
            {
                int x = fromX + (int)Math.Round((double)deltaX * step / steps);
                int y = fromY + (int)Math.Round((double)deltaY * step / steps);
                bool blocks = IsBlocking(x, y, eyeHeightMetres);
                if (isInsideObstacle && !blocks)
                {
                    return false;
                }

                isInsideObstacle |= blocks;
            }

            return !isInsideObstacle || IsBlocking(toX, toY, eyeHeightMetres);
        }

        private bool IsBlocking(int x, int y, float eyeHeightMetres)
        {
            bool isInside = x >= 0 && x < _width && y >= 0 && y < _height;
            return isInside && _blocker.ObstacleHeightAt(x, y) >= eyeHeightMetres;
        }

        private int ToCell(float worldCoordinate)
        {
            return (int)Math.Floor(worldCoordinate / _cellSize);
        }
    }
}
