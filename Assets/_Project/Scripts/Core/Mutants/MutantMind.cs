using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>One mutant's view of the humans it hunts: whether it sees any now, and where the nearest one is.</summary>
    public sealed class MutantMind
    {
        private readonly PreySense _nearest;
        private readonly IReadOnlyList<ICombatTarget> _prey;

        public MutantMind(MutantSenses senses, PreySense nearest, IReadOnlyList<ICombatTarget> prey)
        {
            Senses = senses ?? throw new ArgumentNullException(nameof(senses));
            _nearest = nearest ?? throw new ArgumentNullException(nameof(nearest));
            _prey = prey ?? throw new ArgumentNullException(nameof(prey));
        }

        public MutantSenses Senses { get; }

        /// <summary>True when it sees prey it may attack; seeing any keeps it alert.</summary>
        public bool SeesPrey(Vector3 position)
        {
            return Senses.Spot(position, _prey);
        }

        public bool TryFindNearestPrey(Vector3 position, out Vector3 preyPosition)
        {
            return _nearest.TryFindNearest(position, out preyPosition);
        }
    }
}
