using System;
using System.Collections.Generic;
using Stilargo.Core.City;

namespace Stilargo.Core.Fog
{
    /// <summary>Adds rows of dense growth to what already stands in the way of sight, per fog cell.</summary>
    public sealed class ThicketSightBlocker : ISightBlocker
    {
        private const float HalfCell = 0.5f;

        private readonly ISightBlocker _others;
        private readonly IReadOnlyList<GroundRect> _thickets;
        private readonly float _heightMetres;
        private readonly float _cellMetres;

        public ThicketSightBlocker(ISightBlocker others, IReadOnlyList<GroundRect> thickets, float heightMetres, float cellMetres)
        {
            _others = others ?? throw new ArgumentNullException(nameof(others));
            _thickets = thickets ?? throw new ArgumentNullException(nameof(thickets));
            _heightMetres = heightMetres;
            _cellMetres = cellMetres;
        }

        public float ObstacleHeightAt(int cellX, int cellY)
        {
            float height = _others.ObstacleHeightAt(cellX, cellY);
            float x = (cellX + HalfCell) * _cellMetres;
            float z = (cellY + HalfCell) * _cellMetres;
            foreach (GroundRect thicket in _thickets)
            {
                if (x >= thicket.MinX && x <= thicket.MaxX && z >= thicket.MinZ && z <= thicket.MaxZ)
                {
                    return Math.Max(height, _heightMetres);
                }
            }

            return height;
        }
    }
}
