using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hud;
using Stilargo.Core.Rival;

namespace Stilargo.Core.Match
{
    /// <summary>One side as the match log describes it: what its commander is doing, its soldiers, houses and money.</summary>
    public sealed class SideStatus
    {
        private const string Format =
            "{0}: {1}, {2} soldiers ({6} wounded at home, {7} downed, {8} being rescued), {3} houses, {4} turrets, ${5}";
        private const string ProfileFormat = "{0} ({1}/{2})";

        private readonly RivalBrain _commander;
        private readonly HouseClaim _houses;
        private IReadOnlyList<ICombatTarget> _units = Array.Empty<ICombatTarget>();
        private Wallet _wallet = new Wallet();
        private IAiProfileToggle _profile;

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

        /// <summary>Shows the side's AI style and difficulty next to its name.</summary>
        public SideStatus WithProfile(IAiProfileToggle profile)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            return this;
        }

        public string Describe()
        {
            string doing = _commander.Current == null ? "not started" : _commander.Current.Name;
            string name = _profile == null ? Name : string.Format(ProfileFormat, Name, _profile.StyleName, _profile.DifficultyName);
            int soldiers = _units.Count(unit => unit.IsAlive);
            int houses = _houses.Houses.Count(house => house.IsAlive);
            int turrets = _houses.Houses.Sum(house => house.Slots.Count(slot => slot.IsFilled && slot.Fortification.IsTurret));
            return string.Format(Format, name, doing, soldiers, houses, turrets, _wallet.Balance, _commander.WithdrawnCount,
                _commander.DownedCount, _commander.RescueCount);
        }
    }
}
