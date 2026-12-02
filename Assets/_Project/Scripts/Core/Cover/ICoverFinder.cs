using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Cover
{
    /// <summary>Looks up cover points around a spot, e.g. for an AI unit that wants to fight from cover.</summary>
    public interface ICoverFinder
    {
        /// <summary>Every cover point within <paramref name="radiusMetres"/> of the point on the ground plane, nearest first.</summary>
        IReadOnlyList<CoverPoint> PointsNear(Vector3 point, float radiusMetres);
    }
}
