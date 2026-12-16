using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Passes each new mutant on to the target lists and keeps a list of the living ones, so the AI can watch for
    /// them. Only final death removes one, so a knocked-out mutant stays registered until it wakes.
    /// </summary>
    public sealed class LiveMutantList : IMutantTargetRegistry
    {
        private readonly IMutantTargetRegistry _inner;
        private readonly List<ICombatTarget> _mutants = new List<ICombatTarget>();

        public LiveMutantList(IMutantTargetRegistry inner)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        /// <summary>Readers skip downed or unconscious mutants while they cannot act.</summary>
        public IReadOnlyList<ICombatTarget> Mutants => _mutants;

        public void Register(ICombatTarget mutant)
        {
            _inner.Register(mutant);
            _mutants.Add(mutant);
            mutant.Died += () => _mutants.Remove(mutant);
        }
    }
}
