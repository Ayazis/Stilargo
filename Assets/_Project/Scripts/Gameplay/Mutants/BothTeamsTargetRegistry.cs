using System;
using Stilargo.Core.Combat;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Registers each mutant with the player's and the rival's target lists.</summary>
    public sealed class BothTeamsTargetRegistry : IMutantTargetRegistry
    {
        private readonly Action<ICombatTarget> _addPlayerTarget;
        private readonly Action<ICombatTarget> _addRivalTarget;

        public BothTeamsTargetRegistry(Action<ICombatTarget> addPlayerTarget, Action<ICombatTarget> addRivalTarget)
        {
            _addPlayerTarget = addPlayerTarget ?? throw new ArgumentNullException(nameof(addPlayerTarget));
            _addRivalTarget = addRivalTarget ?? throw new ArgumentNullException(nameof(addRivalTarget));
        }

        public void Register(ICombatTarget mutant)
        {
            if (mutant == null)
            {
                throw new ArgumentNullException(nameof(mutant));
            }

            _addPlayerTarget(mutant);
            _addRivalTarget(mutant);
        }
    }
}
