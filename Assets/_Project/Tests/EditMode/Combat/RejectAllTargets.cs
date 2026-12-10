using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class RejectAllTargets : ITargetFilter
    {
        public bool Allows(Vector3 unitPosition, ICombatTarget target)
        {
            return false;
        }
    }
}
