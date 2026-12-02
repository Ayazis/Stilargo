using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Feeds what units and houses do into <see cref="ExperienceAwards"/> for both teams, and keeps each unit's combat
    /// numbers in step with its soldier's levels. Only enemy soldiers count for hits, kills and sightings, not houses.
    /// </summary>
    internal sealed class SoldierExperienceFeed
    {
        // Dead units stay in here: a killing shot reports its hit after the target's death has already been announced.
        private readonly Dictionary<ICombatTarget, Soldier> _soldierByUnit = new Dictionary<ICombatTarget, Soldier>();
        private readonly ExperienceAwards _awards;
        private readonly SoldierCombatSync _sync;

        public SoldierExperienceFeed(SoldierSettings soldiers, ExperienceSettings experience)
        {
            if (soldiers == null)
            {
                throw new ArgumentNullException(nameof(soldiers));
            }

            Progression = new SkillProgression(experience, soldiers.MaxLevel);
            _awards = new ExperienceAwards(experience, Progression);
            _sync = new SoldierCombatSync(new SoldierCombatModifiers(soldiers), Progression);
        }

        public SkillProgression Progression { get; }

        /// <param name="baseHitChance">The unit's weapon hit chance before skills.</param>
        public void Watch(Soldier soldier, CombatUnit unit, float baseHitChance)
        {
            UnitCombat combat = unit.Combat;
            _soldierByUnit.Add(unit, soldier);
            _sync.Track(soldier, combat, baseHitChance);
            combat.Fired += target => OnHit(soldier, target);
            combat.EnemySighted += target => OnSighted(soldier, target);
            unit.Died += () => _sync.Untrack(soldier);
        }

        /// <summary>Soldiers garrisoned in a house earn Engineering when it is repaired or fortified.</summary>
        public void WatchHouses(HouseLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            foreach (ClaimedHouse house in ledger.Houses)
            {
                WatchHouse(house);
            }

            ledger.HouseCreated += WatchHouse;
        }

        private void WatchHouse(ClaimedHouse house)
        {
            house.FortificationBuilt += slot => _awards.Fortification(CrewOf(house));
            house.Restored += repaired => _awards.Repair(CrewOf(repaired));
        }

        private void OnHit(Soldier shooter, ICombatTarget target)
        {
            if (!_soldierByUnit.ContainsKey(target))
            {
                return;
            }

            _awards.Hit(shooter);
            if (!target.IsAlive)
            {
                _awards.Kill(shooter);
            }
        }

        private void OnSighted(Soldier spotter, ICombatTarget target)
        {
            if (_soldierByUnit.ContainsKey(target))
            {
                _awards.Sighting(spotter);
            }
        }

        private List<Soldier> CrewOf(ClaimedHouse house)
        {
            var crew = new List<Soldier>();
            foreach (GarrisonSlot slot in house.Building.Slots)
            {
                if (TryFindSoldierIn(slot, out Soldier soldier) && house.IsOwnedBy(soldier.Team))
                {
                    crew.Add(soldier);
                }
            }

            return crew;
        }

        private bool TryFindSoldierIn(GarrisonSlot slot, out Soldier soldier)
        {
            soldier = null;
            if (!slot.IsOccupied || !(slot.Occupant is Component occupant))
            {
                return false;
            }

            CombatUnit unit = occupant.GetComponent<CombatUnit>();
            return unit != null && _soldierByUnit.TryGetValue(unit, out soldier);
        }
    }
}
