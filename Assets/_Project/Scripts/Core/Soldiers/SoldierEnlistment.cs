using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Soldiers
{
    /// <summary>Puts a new soldier on a team's roster.</summary>
    public sealed class SoldierEnlistment
    {
        private readonly SoldierFactory _factory;

        public SoldierEnlistment(SoldierSettings settings, IRandomSource random)
        {
            _factory = new SoldierFactory(settings, random);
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
    }
}
