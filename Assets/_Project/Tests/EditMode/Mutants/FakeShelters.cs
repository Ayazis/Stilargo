using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class FakeShelters : IShelteredTargets
    {
        public HashSet<ICombatTarget> Sheltered { get; } = new HashSet<ICombatTarget>();

        public bool IsSheltered(ICombatTarget target)
        {
            return Sheltered.Contains(target);
        }
    }
}
