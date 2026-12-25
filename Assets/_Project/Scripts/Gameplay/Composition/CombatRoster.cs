using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Fortification;
using Stilargo.Core.Injuries;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Builds each side's combat and keeps the live lists that units target, so a downed or dead unit leaves
    /// the enemy lists, the selection candidates and the selection in one place, and a rescued one comes back.
    /// </summary>
    internal sealed class CombatRoster
    {
        private readonly List<ICombatTarget> _playerTargets = new List<ICombatTarget>();
        private readonly List<ICombatTarget> _enemyTargets = new List<ICombatTarget>();
        private readonly List<ICombatTarget> _playerUnits = new List<ICombatTarget>();
        private readonly List<ICombatTarget> _enemyUnits = new List<ICombatTarget>();
        private readonly List<CombatUnit> _playerDowned = new List<CombatUnit>();
        private readonly List<CombatUnit> _enemyDowned = new List<CombatUnit>();
        private readonly List<ISelectable> _selectableUnits = new List<ISelectable>();
        private readonly List<HealthBarSource> _healthBars = new List<HealthBarSource>();
        private readonly Dictionary<ISelectable, UnitCombat> _combatByUnit = new Dictionary<ISelectable, UnitCombat>();
        private readonly Dictionary<ISelectable, Soldier> _soldierByUnit = new Dictionary<ISelectable, Soldier>();
        private readonly Dictionary<ISelectable, SoldierVitals> _vitalsByUnit = new Dictionary<ISelectable, SoldierVitals>();
        private readonly Roster _playerSoldiers = new Roster(Team.Blue);
        private readonly Roster _enemySoldiers = new Roster(Team.Red);
        private readonly CombatRosterSettings _settings;
        private readonly FieldMedicine _medicine;
        private readonly IRandomSource _random = new SystemRandomSource();
        private readonly IVisibilityQuery _playerVisibility;
        private readonly IVisibilityQuery _enemyVisibility;
        private readonly IVisibilityQuery _ownBarVisibility = new AlwaysVisible();
        private readonly ITargetPriority _playerPriority = new NearestTargetPriority();

        // The rival focuses its fire: each of its units picks the weakest target it sees, so they finish one off together.
        private readonly ITargetPriority _enemyPriority = new WeakestTargetPriority();
        private UnitSelection _selection;

        /// <param name="playerVisibility">The player's fog of war; player units only target enemies it shows.</param>
        /// <param name="enemyVisibility">The rival's fog of war; its units only target player units it shows.</param>
        public CombatRoster(CombatRosterSettings settings, IVisibilityQuery playerVisibility, IVisibilityQuery enemyVisibility)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _playerVisibility = playerVisibility ?? throw new ArgumentNullException(nameof(playerVisibility));
            _enemyVisibility = enemyVisibility ?? throw new ArgumentNullException(nameof(enemyVisibility));
            _medicine = new FieldMedicine(new FirstAidRule(settings.Injuries), settings.Experience);
        }

        /// <summary>Live list of player units the selection can pick from; downed and dead units leave it.</summary>
        public IReadOnlyList<ISelectable> SelectableUnits => _selectableUnits;

        public IReadOnlyDictionary<ISelectable, UnitCombat> CombatByUnit => _combatByUnit;

        /// <summary>The soldier behind each living player unit.</summary>
        public IReadOnlyDictionary<ISelectable, Soldier> SoldierByUnit => _soldierByUnit;

        /// <summary>The health and injuries of each living player unit.</summary>
        public IReadOnlyDictionary<ISelectable, SoldierVitals> VitalsByUnit => _vitalsByUnit;

        /// <summary>Every soldier the player has had, the fallen included.</summary>
        public Roster PlayerSoldiers => _playerSoldiers;

        /// <summary>Every soldier the rival has had, the fallen included.</summary>
        public Roster EnemySoldiers => _enemySoldiers;

        /// <summary>Live list of every unit's health bar, both sides; a unit's bar leaves when it dies.</summary>
        public IReadOnlyList<HealthBarSource> HealthBars => _healthBars;

        /// <summary>Live list of the player's soldiers that can fight, recruits included; houses are not in it.</summary>
        public IReadOnlyList<ICombatTarget> PlayerUnits => _playerUnits;

        /// <summary>Live list of the rival's soldiers that can fight, recruits included; houses are not in it.</summary>
        public IReadOnlyList<ICombatTarget> EnemyUnits => _enemyUnits;

        /// <summary>Live list of the player's downed soldiers.</summary>
        public IReadOnlyList<CombatUnit> PlayerDowned => _playerDowned;

        /// <summary>Live list of the rival's downed soldiers.</summary>
        public IReadOnlyList<CombatUnit> EnemyDowned => _enemyDowned;

        /// <summary>Live list of everything the rival may shoot: the player's units and houses.</summary>
        public IReadOnlyList<ICombatTarget> PlayerTargets => _playerTargets;

        /// <summary>Live list of everything the player may shoot: the rival's units and houses.</summary>
        public IReadOnlyList<ICombatTarget> EnemyTargets => _enemyTargets;

        /// <summary>Call once the selection exists, so downed and dead units can leave it.</summary>
        public void AttachSelection(UnitSelection selection)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
        }

        /// <summary>Call every frame: standing teammates give first aid to downed ones, on both sides.</summary>
        public void TickFirstAid()
        {
            _medicine.Tick(_playerUnits, _playerDowned);
            _medicine.Tick(_enemyUnits, _enemyDowned);
        }

        /// <summary>Call after <see cref="SelectableUnit.Construct"/>, which places the agent and creates its orders.</summary>
        public void AddPlayerUnit(SelectableUnit unit, CombatUnit combatUnit, HitEffectView hitEffect)
        {
            Soldier soldier = _settings.Enlistment.Enlist(_playerSoldiers);
            UnitSideSettings side = _settings.PlayerSide;
            UnitCombat combat = CreateCombat(side, _playerVisibility, _playerPriority);
            SoldierVitals vitals = CreateVitals(side);
            CombatUnitSetup setup = Setup(combat, vitals, _enemyTargets).WithOrders(unit.Orders).WithSoldier(soldier);
            Construct(combatUnit, setup, hitEffect);
            SuppressTargetsOf(combatUnit);
            _settings.Experience.Watch(soldier, combatUnit, side.Weapon.HitChance);

            _combatByUnit.Add(unit, combat);
            _soldierByUnit.Add(unit, soldier);
            _vitalsByUnit.Add(unit, vitals);
            StandPlayerUnit(unit, combatUnit);
            AddHealthBar(combatUnit, new HealthBarSource(combatUnit, _ownBarVisibility, false));
            combatUnit.Downed += () => DownPlayerUnit(unit, combatUnit);
            combatUnit.Rescued += () => StandPlayerUnit(unit, combatUnit);
            combatUnit.Died += () => RemovePlayerUnit(unit, combatUnit);
        }

        /// <param name="orders">The AI's move orders for this unit.</param>
        public void AddEnemyUnit(CombatUnit combatUnit, HitEffectView hitEffect, IUnitOrders orders)
        {
            Soldier soldier = _settings.Enlistment.Enlist(_enemySoldiers);
            UnitSideSettings side = _settings.EnemySide;
            UnitCombat combat = CreateCombat(side, _enemyVisibility, _enemyPriority);
            CombatUnitSetup setup = Setup(combat, CreateVitals(side), _playerTargets).WithOrders(orders).WithSoldier(soldier);
            Construct(combatUnit, setup, hitEffect);
            SuppressTargetsOf(combatUnit);
            _settings.Experience.Watch(soldier, combatUnit, side.Weapon.HitChance);

            StandEnemyUnit(combatUnit);
            AddHealthBar(combatUnit, new HealthBarSource(combatUnit, _playerVisibility, true));
            combatUnit.Downed += () => DownEnemyUnit(combatUnit);
            combatUnit.Rescued += () => StandEnemyUnit(combatUnit);
            combatUnit.Died += () => RemoveEnemyUnit(combatUnit);
        }

        /// <summary>Keeps a player unit out of the player's hands: nobody can select, target or order it.</summary>
        public void SetAside(SelectableUnit unit, CombatUnit combatUnit)
        {
            LeaveFightingLists(unit, combatUnit);
            ShowHealthBar(combatUnit, _playerVisibility);
        }

        /// <summary>Gives the player a unit that was <see cref="SetAside"/>.</summary>
        public void BringIn(SelectableUnit unit, CombatUnit combatUnit)
        {
            StandPlayerUnit(unit, combatUnit);
            ShowHealthBar(combatUnit, _ownBarVisibility);
        }

        /// <summary>Takes a rival soldier out of the match for good, as if it had never joined.</summary>
        public void RetireEnemyUnit(CombatUnit combatUnit)
        {
            RemoveEnemyUnit(combatUnit);
            _healthBars.RemoveAll(bar => bar.IsOf(combatUnit));
        }

        /// <summary>Adds something enemies may shoot that is not a unit, such as the claimed house. It leaves when it dies.</summary>
        public void AddPlayerTarget(ICombatTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            _playerTargets.Add(target);
            target.Died += () => _playerTargets.Remove(target);
        }

        /// <summary>Adds something the player's units may shoot that is not a unit, such as a rival house. It leaves when it dies.</summary>
        public void AddEnemyTarget(ICombatTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            _enemyTargets.Add(target);
            target.Died += () => _enemyTargets.Remove(target);
        }

        // Someone set aside is only seen where the player's soldiers look; one of their own always shows.
        private void ShowHealthBar(CombatUnit combatUnit, IVisibilityQuery visibility)
        {
            _healthBars.RemoveAll(bar => bar.IsOf(combatUnit));
            AddHealthBar(combatUnit, new HealthBarSource(combatUnit, visibility, false));
        }

        private void AddHealthBar(CombatUnit combatUnit, HealthBarSource bar)
        {
            _healthBars.Add(bar);
            combatUnit.Died += () => _healthBars.Remove(bar);
        }

        private static void Construct(CombatUnit combatUnit, CombatUnitSetup setup, HitEffectView hitEffect)
        {
            combatUnit.Construct(setup);
            hitEffect.Construct(combatUnit.Combat);
        }

        private UnitCombat CreateCombat(UnitSideSettings side, IVisibilityQuery visibility, ITargetPriority priority)
        {
            var combat = new UnitCombat(new Weapon(side.Weapon), priority, new CombatAwareness(side.SightRangeMetres, visibility));
            combat.SetStance(_settings.Stances.Defensive);
            return combat;
        }

        private SoldierVitals CreateVitals(UnitSideSettings side)
        {
            var vitals = new SoldierVitals(side.MaxHealth, _settings.Injuries, _random);
            if (side.IsInvulnerable)
            {
                vitals.MakeInvulnerable();
            }

            return vitals;
        }

        private CombatUnitSetup Setup(UnitCombat combat, SoldierVitals vitals, IReadOnlyList<ICombatTarget> enemies)
        {
            return new CombatUnitSetup(combat, vitals, enemies).WithSuppression(new Suppression(_settings.Suppression));
        }

        // Every shot at a soldier pins them down a little, hit or miss; shots at houses don't.
        private static void SuppressTargetsOf(CombatUnit shooter)
        {
            shooter.Combat.Fired += target =>
            {
                if (target is CombatUnit unit)
                {
                    unit.Suppression.TakeHit(shooter.Position);
                }
            };
            shooter.Combat.Missed += target =>
            {
                if (target is CombatUnit unit)
                {
                    unit.Suppression.TakeNearMiss(shooter.Position);
                }
            };
        }

        private void StandPlayerUnit(SelectableUnit unit, CombatUnit combatUnit)
        {
            _playerDowned.Remove(combatUnit);
            _medicine.Forget(combatUnit);
            _playerTargets.Add(combatUnit);
            _playerUnits.Add(combatUnit);
            _selectableUnits.Add(unit);
        }

        private void DownPlayerUnit(SelectableUnit unit, CombatUnit combatUnit)
        {
            LeaveFightingLists(unit, combatUnit);
            _playerDowned.Add(combatUnit);
        }

        private void RemovePlayerUnit(SelectableUnit unit, CombatUnit combatUnit)
        {
            LeaveFightingLists(unit, combatUnit);
            _playerDowned.Remove(combatUnit);
            _medicine.Forget(combatUnit);
            _combatByUnit.Remove(unit);
            _soldierByUnit.Remove(unit);
            _vitalsByUnit.Remove(unit);
        }

        private void LeaveFightingLists(SelectableUnit unit, CombatUnit combatUnit)
        {
            _playerTargets.Remove(combatUnit);
            _playerUnits.Remove(combatUnit);
            _selectableUnits.Remove(unit);

            if (_selection != null)
            {
                _selection.Remove(unit);
            }
        }

        private void StandEnemyUnit(CombatUnit combatUnit)
        {
            _enemyDowned.Remove(combatUnit);
            _medicine.Forget(combatUnit);
            _enemyTargets.Add(combatUnit);
            _enemyUnits.Add(combatUnit);
        }

        private void DownEnemyUnit(CombatUnit combatUnit)
        {
            _enemyTargets.Remove(combatUnit);
            _enemyUnits.Remove(combatUnit);
            _enemyDowned.Add(combatUnit);
        }

        private void RemoveEnemyUnit(CombatUnit combatUnit)
        {
            _enemyTargets.Remove(combatUnit);
            _enemyUnits.Remove(combatUnit);
            _enemyDowned.Remove(combatUnit);
            _medicine.Forget(combatUnit);
        }
    }
}
