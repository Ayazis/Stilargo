using System.Numerics;

namespace Stilargo.Core.Combat
{
    /// <summary>
    /// A further check on an enemy that is already within sight range, e.g. a view cone or a line of sight.
    /// Positions are world space, Y up.
    /// </summary>
    public interface ITargetFilter
    {
        bool Allows(Vector3 unitPosition, ICombatTarget target);
    }
}
