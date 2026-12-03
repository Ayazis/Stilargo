using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Passes each new mutant on to the target lists and keeps a list of the living ones, so the AI can watch for
    /// them. Dead mutants are dropped when the next one joins.
    /// </summary>
    public sealed class LiveMutantList : IMutantTargetRegistry
    {
        private readonly IMutantTargetRegistry _inner;
        private readonly List<ICombatTarget> _mutants = new List<ICombatTarget>();

        public LiveMutantList(IMutantTargetRegistry inner)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        /// <summary>The mutants that joined; readers skip any that died since.</summary>
        public IReadOnlyList<ICombatTarget> Mutants => _mutants;

        public void Register(ICombatTarget mutant)
        {
            _inner.Register(mutant);
            _mutants.RemoveAll(existing => !existing.IsAlive);
            _mutants.Add(mutant);
        }
    }
}
