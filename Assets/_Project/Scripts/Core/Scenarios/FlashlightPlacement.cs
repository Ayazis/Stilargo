using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Scenarios
{
    /// <summary>Where in a room the flashlight lies: a few steps from the soldier, shining into the longest stretch of floor.</summary>
    public sealed class FlashlightPlacement
    {
        private const double WantedMetresFromSoldier = 2.2;

        private readonly IReadOnlyList<GridPosition> _freeCells;
        private readonly double _cellMetres;

        public FlashlightPlacement(IEnumerable<GridPosition> freeCells, float cellMetres)
        {
            _freeCells = (freeCells ?? throw new ArgumentNullException(nameof(freeCells))).ToList();
            _cellMetres = cellMetres > 0f ? cellMetres : throw new ArgumentOutOfRangeException(nameof(cellMetres), cellMetres, "Must be positive.");
            if (_freeCells.Count == 0)
            {
                throw new ArgumentException("The room has no free floor for the flashlight.", nameof(freeCells));
            }
        }

        /// <summary>The cells it can lie on, the best one first.</summary>
        public IReadOnlyList<GridPosition> CellsFor(GridPosition soldier)
        {
            return _freeCells.OrderBy(cell => Math.Abs(MetresBetween(cell, soldier) - WantedMetresFromSoldier)).ToList();
        }

        /// <summary>The cell a flashlight on <paramref name="cell"/> points at.</summary>
        public GridPosition AimFrom(GridPosition cell)
        {
            return _freeCells.OrderByDescending(other => MetresBetween(other, cell)).First();
        }

        private double MetresBetween(GridPosition a, GridPosition b)
        {
            double east = a.X - b.X;
            double north = a.Y - b.Y;
            return Math.Sqrt((east * east) + (north * north)) * _cellMetres;
        }
    }
}
