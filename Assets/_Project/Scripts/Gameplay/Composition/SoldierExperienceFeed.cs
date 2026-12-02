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
        // Downed and dead units stay in here: a downing shot reports its hit after the target has already left the lists.
        private readonly Dictionary<ICombatTarget, Soldier> _soldierByUnit = new Dictionary<ICombatTarget, Soldier>();
        private readonly SoldierCombatSync _sync;

        public SoldierExperienceFeed(SoldierSettings soldiers, ExperienceSettings experience)
        {
            if (soldiers == null)
            {
                throw new ArgumentNullException(nameof(soldiers));
            }

            Progression = new SkillProgression(experience, soldiers.MaxLevel);
            Awards = new ExperienceAwards(experience, Progression);
            _sync = new SoldierCombatSync(new SoldierCombatModifiers(soldiers), Progression);
        }

        public SkillProgression Progression { get; }

        public ExperienceAwards Awards { get; }

        /// <summary>The soldier behind a watched unit; throws for anything else, since that is a caller bug.</summary>
        public Soldier SoldierOf(ICombatTarget unit)
        {
            if (!_soldierByUnit.TryGetValue(unit, out Soldier soldier))
            {
                throw new ArgumentException("This unit has no soldier.", nameof(unit));
            }

            return soldier;
        }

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
            house.FortificationBuilt += slot => Awards.Fortification(CrewOf(house));
            house.Restored += repaired => Awards.Repair(CrewOf(repaired));
        }

        private void OnHit(Soldier shooter, ICombatTarget target)
        {
            if (!_soldierByUnit.ContainsKey(target))
            {
                return;
            }

            Awards.Hit(shooter);
            if (!target.IsAlive)
            {
                Awards.Kill(shooter);
            }
        }

        private void OnSighted(Soldier spotter, ICombatTarget target)
        {
            if (_soldierByUnit.ContainsKey(target))
            {
                Awards.Sighting(spotter);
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
