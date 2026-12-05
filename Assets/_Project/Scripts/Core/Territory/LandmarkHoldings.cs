using System;
using System.Collections.Generic;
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
            // A loop rather than LINQ: recruit costs and income ask every frame.
            int count = 0;
            IReadOnlyList<ClaimedHouse> houses = _ledger.Houses;
            for (int i = 0; i < houses.Count; i++)
            {
                if (houses[i].IsOwnedBy(team) && houses[i].Building.Plot.Use == use)
                {
                    count++;
                }
            }

            return count;
        }

        public bool Holds(Team team, PlotUse use)
        {
            return Count(team, use) > 0;
        }
    }
}
