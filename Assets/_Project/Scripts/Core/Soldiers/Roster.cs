using System;
using System.Collections.Generic;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Soldiers
{
    /// <summary>Every soldier one team has had, the fallen included.</summary>
    public sealed class Roster
    {
        private readonly List<Soldier> _soldiers = new List<Soldier>();

        public Roster(Team team)
        {
            Team = team;
        }

        public event Action<Soldier> Added;

        public Team Team { get; }

        public IReadOnlyList<Soldier> Soldiers => _soldiers;

        public void Add(Soldier soldier)
        {
            if (soldier == null)
            {
                throw new ArgumentNullException(nameof(soldier));
            }

            if (soldier.Team != Team)
            {
                throw new ArgumentException($"{soldier.Name} belongs to {soldier.Team}, not {Team}.", nameof(soldier));
            }

            if (_soldiers.Contains(soldier))
            {
                throw new ArgumentException($"{soldier.Name} is already on the roster.", nameof(soldier));
            }

            _soldiers.Add(soldier);
            Added?.Invoke(soldier);
        }
    }
}
