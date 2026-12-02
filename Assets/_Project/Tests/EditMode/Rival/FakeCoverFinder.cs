using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Cover;

namespace Stilargo.Tests.EditMode.Rival
{
    /// <summary>Holds the cover points a test adds and finds them like the real map: within the radius, nearest first.</summary>
    internal sealed class FakeCoverFinder : ICoverFinder
    {
        private readonly List<CoverPoint> _points = new List<CoverPoint>();

        public CoverPoint Add(Vector3 position)
        {
            var point = new CoverPoint(position, Vector3.UnitX, CombatProtection.None);
            _points.Add(point);
            return point;
        }

        public IReadOnlyList<CoverPoint> PointsNear(Vector3 point, float radiusMetres)
        {
            return _points
                .Where(candidate => GroundDistance.Between(point, candidate.Position) <= radiusMetres)
                .OrderBy(candidate => GroundDistance.Between(point, candidate.Position))
                .ToList();
        }
    }
}
