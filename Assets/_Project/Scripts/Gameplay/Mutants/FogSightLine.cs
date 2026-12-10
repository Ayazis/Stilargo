using System;
using Stilargo.Core.Fog;
using Stilargo.Core.Mutants;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>A mutant's line of sight, traced over the same building heights the fog of war uses.</summary>
    public sealed class FogSightLine : ISightLine
    {
        private readonly VisibilityGrid _grid;
        private readonly float _eyeHeightMetres;

        public FogSightLine(VisibilityGrid grid, float eyeHeightMetres)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (!(eyeHeightMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(eyeHeightMetres), eyeHeightMetres, "Eye height must be positive.");
            }

            _eyeHeightMetres = eyeHeightMetres;
        }

        public bool IsClear(System.Numerics.Vector3 from, System.Numerics.Vector3 to)
        {
            return _grid.HasLineOfSight(new WorldPoint(from.X, from.Z), new WorldPoint(to.X, to.Z), _eyeHeightMetres);
        }
    }
}
