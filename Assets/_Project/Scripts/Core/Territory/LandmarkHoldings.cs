using System;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Territory
{
    /// <summary>Which landmarks each team holds right now: standing buildings of that use that the team owns.</summary>
    public sealed class LandmarkHoldings
    {
        private readonly HouseLedger _ledger;

        public LandmarkHoldings(HouseLedger ledger)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        }

        public int Count(Team team, PlotUse use)
        {
            return _ledger.Houses.Count(house => house.IsOwnedBy(team) && house.Building.Plot.Use == use);
        }

        public bool Holds(Team team, PlotUse use)
        {
            return Count(team, use) > 0;
        }
    }
}
