using System.Numerics;

namespace Stilargo.Core.Combat
{
    /// <summary>No further check: every enemy within sight range may be picked (the default for soldiers).</summary>
    public sealed class AllowAllTargets : ITargetFilter
    {
        public bool Allows(Vector3 unitPosition, ICombatTarget target)
        {
            return true;
        }
    }
}
