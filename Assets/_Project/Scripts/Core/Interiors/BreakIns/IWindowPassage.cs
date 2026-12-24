using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>The way over one window's sill, as soldiers use it.</summary>
    public interface IWindowPassage
    {
        /// <summary>Whether a point is inside the house the window belongs to.</summary>
        bool IsInside(Vector3 point);

        /// <summary>Where a climb starts or ends on one side of the window.</summary>
        Vector3 Landing(bool isInside);

        /// <summary>Opens the way for a soldier, for as long as <paramref name="isComing"/> holds and until they are over.</summary>
        void OpenFor(Func<bool> isComing);
    }
}
