using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// Finds the nearest living prey anywhere on the map, so a wandering group's home drifts towards the soldiers.
    /// Whether a mutant actually sees prey is up to <see cref="MutantSenses"/>.
    /// </summary>
    public sealed class PreySense
    {
        private readonly IReadOnlyList<ICombatTarget> _prey;

        public PreySense(IReadOnlyList<ICombatTarget> prey)
        {
            _prey = prey ?? throw new ArgumentNullException(nameof(prey));
        }

        /// <summary>The nearest living prey anywhere on the map; false when there is none.</summary>
        public bool TryFindNearest(Vector3 position, out Vector3 preyPosition)
        {
            preyPosition = position;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < _prey.Count; i++)
            {
                ICombatTarget target = _prey[i];
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                float distance = GroundDistance.Between(position, target.Position);
                if (distance < nearest)
                {
                    nearest = distance;
                    preyPosition = target.Position;
                }
            }

            return !float.IsPositiveInfinity(nearest);
        }
    }
}
