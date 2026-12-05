using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>Tells whether a mutant has living prey within sight, so it hunts instead of wandering.</summary>
    public sealed class PreySense
    {
        private readonly float _sightRangeMetres;
        private readonly IReadOnlyList<ICombatTarget> _prey;

        public PreySense(float sightRangeMetres, IReadOnlyList<ICombatTarget> prey)
        {
            if (!(sightRangeMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(sightRangeMetres), sightRangeMetres, "Sight range must be positive.");
            }

            _sightRangeMetres = sightRangeMetres;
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

        public bool SeesPrey(Vector3 position)
        {
            for (int i = 0; i < _prey.Count; i++)
            {
                ICombatTarget target = _prey[i];
                if (target != null && target.IsAlive && GroundDistance.Between(position, target.Position) <= _sightRangeMetres)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
