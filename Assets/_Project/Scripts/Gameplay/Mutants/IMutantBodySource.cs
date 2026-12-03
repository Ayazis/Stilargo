using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Makes a fresh, not yet constructed body for a mutant at a world position.</summary>
    public interface IMutantBodySource
    {
        CombatUnit Create(Vector3 position);
    }
}
