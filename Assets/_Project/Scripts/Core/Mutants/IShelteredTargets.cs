using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>Tells whether a target is inside a building (garrisoned), where mutants leave it alone unless provoked.</summary>
    public interface IShelteredTargets
    {
        bool IsSheltered(ICombatTarget target);
    }
}
