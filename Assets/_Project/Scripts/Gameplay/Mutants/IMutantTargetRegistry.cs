using Stilargo.Core.Combat;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Makes a mutant something both teams may shoot.</summary>
    public interface IMutantTargetRegistry
    {
        void Register(ICombatTarget mutant);
    }
}
