using System.Collections.Generic;
using Stilargo.Core.Garrison;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Training;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Training
{
    /// <summary>Finds the soldiers behind a building's occupied garrison slots, for both teams.</summary>
    public sealed class GarrisonedSoldiers : IStationedSoldiers
    {
        private readonly Dictionary<Component, CombatUnit> _unitByOccupant = new Dictionary<Component, CombatUnit>();

        public IEnumerable<Soldier> In(GarrisonBuilding building)
        {
            foreach (GarrisonSlot slot in building.Slots)
            {
                Soldier soldier = SoldierOf(slot.Occupant);
                if (soldier != null)
                {
                    yield return soldier;
                }
            }
        }

        // Occupants are the units' garrison components next to their CombatUnit; lookups are cached per occupant.
        private Soldier SoldierOf(object occupant)
        {
            Component component = occupant as Component;
            if (component == null)
            {
                return null;
            }

            if (!_unitByOccupant.TryGetValue(component, out CombatUnit unit))
            {
                unit = component.GetComponent<CombatUnit>();
                _unitByOccupant.Add(component, unit);
            }

            return unit == null || unit.Soldier == null || !unit.IsAlive ? null : unit.Soldier;
        }
    }
}
