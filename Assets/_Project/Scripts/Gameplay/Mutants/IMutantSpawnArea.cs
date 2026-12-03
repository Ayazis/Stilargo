using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Finds a street spot where a mutant group may appear.</summary>
    public interface IMutantSpawnArea
    {
        bool TryFindSpawnPoint(out Vector3 point);
    }
}
