using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Soldiers
{
    /// <summary>Puts a new soldier on a team's roster and works out the combat numbers that soldier fights with.</summary>
    public sealed class SoldierEnlistment
    {
        private readonly SoldierFactory _factory;
        private readonly SoldierCombatModifiers _modifiers;

        public SoldierEnlistment(SoldierSettings settings, IRandomSource random)
        {
            _factory = new SoldierFactory(settings, random);
            _modifiers = new SoldierCombatModifiers(settings);
        }

        public Soldier Enlist(Roster roster)
        {
            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            Soldier soldier = _factory.Create(roster.Team);
            roster.Add(soldier);
            return soldier;
        }

        /// <summary>The side's base numbers adjusted by this soldier's skills.</summary>
        public UnitSideSettings CombatSettingsFor(UnitSideSettings side, Soldier soldier)
        {
            return _modifiers.Apply(side, soldier);
        }
    }
}
