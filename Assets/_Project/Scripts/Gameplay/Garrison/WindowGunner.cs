using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Garrison;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Garrison
{
    /// <summary>
    /// While its unit is garrisoned, watches for the nearest enemy its side can see within sight range and, when that
    /// enemy is outside the current window's arc, moves the unit to a free window (or roof spot) that covers it.
    /// </summary>
    public sealed class WindowGunner : MonoBehaviour
    {
        private CombatUnit _unit;
        private GarrisonOccupant _occupant;
        private WindowSwitcher _switcher;
        private IVisibilityQuery _sight;

        private bool IsConstructed => _unit != null;

        public void Construct(GarrisonOccupant occupant, WindowSwitcher switcher, IVisibilityQuery sight)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _occupant = occupant != null ? occupant : throw new ArgumentNullException(nameof(occupant));
            _switcher = switcher ?? throw new ArgumentNullException(nameof(switcher));
            _sight = sight ?? throw new ArgumentNullException(nameof(sight));
            CombatUnit unit = occupant.GetComponent<CombatUnit>();
            if (unit == null || unit.Combat == null)
            {
                throw new InvalidOperationException($"{occupant.name} needs a constructed {nameof(CombatUnit)} before it can fight from windows.");
            }

            _unit = unit;
        }

        private void Update()
        {
            if (!IsConstructed || !_unit.IsAlive || !_occupant.IsGarrisoned)
            {
                return;
            }

            _switcher.Tick(Time.deltaTime);
            GarrisonSlot current = _occupant.CurrentSlot;
            if (!TryFindNearestThreat(current.Position, out System.Numerics.Vector3 threat))
            {
                return;
            }

            if (_switcher.TryPick(_occupant.OccupiedBuilding, current, threat, out GarrisonSlot better))
            {
                _occupant.MoveToSlot(better);
            }
        }

        private bool TryFindNearestThreat(System.Numerics.Vector3 from, out System.Numerics.Vector3 threat)
        {
            threat = from;
            float nearest = _unit.Combat.EffectiveSightRange;
            bool found = false;
            IReadOnlyList<ICombatTarget> enemies = _unit.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ICombatTarget enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive || !_sight.IsVisible(enemy.Position))
                {
                    continue;
                }

                float distance = GroundDistance.Between(from, enemy.Position);
                if (distance <= nearest)
                {
                    nearest = distance;
                    threat = enemy.Position;
                    found = true;
                }
            }

            return found;
        }
    }
}
