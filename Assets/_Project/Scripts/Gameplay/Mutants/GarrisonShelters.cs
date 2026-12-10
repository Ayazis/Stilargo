using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Garrison;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>A target is sheltered while its <see cref="GarrisonOccupant"/> sits in a building slot.</summary>
    public sealed class GarrisonShelters : IShelteredTargets
    {
        // Rival units get their occupant component only when they first garrison, so a missing one is looked up again later.
        private readonly Dictionary<ICombatTarget, GarrisonOccupant> _occupants = new Dictionary<ICombatTarget, GarrisonOccupant>();

        public bool IsSheltered(ICombatTarget target)
        {
            GarrisonOccupant occupant = OccupantOf(target);
            return occupant != null && occupant.IsGarrisoned;
        }

        private GarrisonOccupant OccupantOf(ICombatTarget target)
        {
            if (_occupants.TryGetValue(target, out GarrisonOccupant cached) && cached != null)
            {
                return cached;
            }

            if (!(target is Component component) || component == null || !component.TryGetComponent(out GarrisonOccupant occupant))
            {
                return null;
            }

            _occupants[target] = occupant;
            return occupant;
        }
    }
}
