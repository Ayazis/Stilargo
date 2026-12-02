using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Fortification;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Builds each side's combat and keeps the live lists that units target, so a dead unit leaves
    /// the enemy lists, the selection candidates, the stance lookup and the selection in one place.
    /// </summary>
    internal sealed class CombatRoster
    {
        private readonly List<ICombatTarget> _playerTargets = new List<ICombatTarget>();
        private readonly List<ICombatTarget> _enemyTargets = new List<ICombatTarget>();
        private readonly List<ICombatTarget> _playerUnits = new List<ICombatTarget>();
        private readonly List<ICombatTarget> _enemyUnits = new List<ICombatTarget>();
        private readonly List<ISelectable> _selectableUnits = new List<ISelectable>();
        private readonly List<HealthBarSource> _healthBars = new List<HealthBarSource>();
        private readonly Dictionary<ISelectable, UnitCombat> _combatByUnit = new Dictionary<ISelectable, UnitCombat>();
        private readonly Dictionary<ISelectable, Soldier> _soldierByUnit = new Dictionary<ISelectable, Soldier>();
        private readonly Roster _playerSoldiers = new Roster(Team.Blue);
        private readonly Roster _enemySoldiers = new Roster(Team.Red);
        private readonly CombatRosterSettings _settings;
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
        }

        /// <summary>Live list of player units the selection can pick from; dead units leave it.</summary>
        public IReadOnlyList<ISelectable> SelectableUnits => _selectableUnits;

        public IReadOnlyDictionary<ISelectable, UnitCombat> CombatByUnit => _combatByUnit;

        /// <summary>The soldier behind each living player unit.</summary>
        public IReadOnlyDictionary<ISelectable, Soldier> SoldierByUnit => _soldierByUnit;

        /// <summary>Every soldier the player has had, the fallen included.</summary>
        public Roster PlayerSoldiers => _playerSoldiers;

        /// <summary>Every soldier the rival has had, the fallen included.</summary>
        public Roster EnemySoldiers => _enemySoldiers;

        /// <summary>Live list of every unit's health bar, both sides; a unit's bar leaves when it dies.</summary>
        public IReadOnlyList<HealthBarSource> HealthBars => _healthBars;

        /// <summary>Live list of the player's living soldiers, recruits included; houses are not in it.</summary>
        public IReadOnlyList<ICombatTarget> PlayerUnits => _playerUnits;

        /// <summary>Live list of the rival's living soldiers, recruits included; houses are not in it.</summary>
        public IReadOnlyList<ICombatTarget> EnemyUnits => _enemyUnits;

        /// <summary>Live list of everything the rival may shoot: the player's units and houses.</summary>
        public IReadOnlyList<ICombatTarget> PlayerTargets => _playerTargets;

        /// <summary>Live list of everything the player may shoot: the rival's units and houses.</summary>
        public IReadOnlyList<ICombatTarget> EnemyTargets => _enemyTargets;

        /// <summary>Call once the selection exists, so dead units can leave it.</summary>
        public void AttachSelection(UnitSelection selection)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
        }

        /// <summary>Call after <see cref="SelectableUnit.Construct"/>, which places the agent and creates its orders.</summary>
        public void AddPlayerUnit(SelectableUnit unit, CombatUnit combatUnit, HitEffectView hitEffect)
        {
            Soldier soldier = _settings.Enlistment.Enlist(_playerSoldiers);
            UnitSideSettings side = _settings.PlayerSide;
            UnitCombat combat = CreateCombat(side, _playerVisibility, _playerPriority);
            var setup = new CombatUnitSetup(combat, new Health(side.MaxHealth), _enemyTargets).WithOrders(unit.Orders);
            Construct(combatUnit, setup, hitEffect);
            _settings.Experience.Watch(soldier, combatUnit, side.Weapon.HitChance);

            _playerTargets.Add(combatUnit);
            _playerUnits.Add(combatUnit);
            _selectableUnits.Add(unit);
            _combatByUnit.Add(unit, combat);
            _soldierByUnit.Add(unit, soldier);
            AddHealthBar(combatUnit, new HealthBarSource(combatUnit, _ownBarVisibility, false));
            combatUnit.Died += () => RemovePlayerUnit(unit, combatUnit);
        }

        /// <param name="orders">The AI's move orders for this unit.</param>
        public void AddEnemyUnit(CombatUnit combatUnit, HitEffectView hitEffect, IUnitOrders orders)
        {
            Soldier soldier = _settings.Enlistment.Enlist(_enemySoldiers);
            UnitSideSettings side = _settings.EnemySide;
            UnitCombat combat = CreateCombat(side, _enemyVisibility, _enemyPriority);
            var setup = new CombatUnitSetup(combat, new Health(side.MaxHealth), _playerTargets).WithOrders(orders);
            Construct(combatUnit, setup, hitEffect);
            _settings.Experience.Watch(soldier, combatUnit, side.Weapon.HitChance);

            _enemyTargets.Add(combatUnit);
            _enemyUnits.Add(combatUnit);
            AddHealthBar(combatUnit, new HealthBarSource(combatUnit, _playerVisibility, true));
            combatUnit.Died += () => RemoveEnemyUnit(combatUnit);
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

        private void RemovePlayerUnit(SelectableUnit unit, CombatUnit combatUnit)
        {
            _playerTargets.Remove(combatUnit);
            _playerUnits.Remove(combatUnit);
            _selectableUnits.Remove(unit);
            _combatByUnit.Remove(unit);
            _soldierByUnit.Remove(unit);

            if (_selection != null)
            {
                _selection.Remove(unit);
            }
        }

        private void RemoveEnemyUnit(CombatUnit combatUnit)
        {
            _enemyTargets.Remove(combatUnit);
            _enemyUnits.Remove(combatUnit);
        }
    }
}
