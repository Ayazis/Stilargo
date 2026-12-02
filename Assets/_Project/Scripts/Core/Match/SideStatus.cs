using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fortification;
using Stilargo.Core.Rival;

namespace Stilargo.Core.Match
{
    /// <summary>One side as the match log describes it: what its commander is doing, its soldiers, houses and money.</summary>
    public sealed class SideStatus
    {
        private const string Format = "{0}: {1}, {2} soldiers, {3} houses, {4} turrets, ${5}";

        private readonly RivalBrain _commander;
        private readonly HouseClaim _houses;
        private IReadOnlyList<ICombatTarget> _units = Array.Empty<ICombatTarget>();
        private Wallet _wallet = new Wallet();

        public SideStatus(string name, RivalBrain commander, HouseClaim houses)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A side needs a name.", nameof(name));
            }

            Name = name;
            _commander = commander ?? throw new ArgumentNullException(nameof(commander));
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
        }

        public string Name { get; }

        public RivalBrain Commander => _commander;

        /// <param name="units">Live list of the side's soldiers.</param>
        public SideStatus WithUnits(IReadOnlyList<ICombatTarget> units)
        {
            _units = units ?? throw new ArgumentNullException(nameof(units));
            return this;
        }

        public SideStatus WithWallet(Wallet wallet)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            return this;
        }

        public string Describe()
        {
            string doing = _commander.Current == null ? "not started" : _commander.Current.Name;
            int soldiers = _units.Count(unit => unit.IsAlive);
            int houses = _houses.Houses.Count(house => house.IsAlive);
            int turrets = _houses.Houses.Sum(house => house.Slots.Count(slot => slot.IsFilled && slot.Fortification.IsTurret));
            return string.Format(Format, Name, doing, soldiers, houses, turrets, _wallet.Balance);
        }
    }
}
