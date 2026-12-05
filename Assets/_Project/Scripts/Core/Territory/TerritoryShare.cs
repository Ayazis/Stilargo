using System;
using System.Collections.Generic;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Territory
{
    /// <summary>How much of the town each team owns, counted in standing buildings out of every claimable one.</summary>
    public sealed class TerritoryShare
    {
        private readonly HouseLedger _ledger;

        public TerritoryShare(HouseLedger ledger, int buildingCount)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            if (buildingCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(buildingCount), buildingCount, "The town needs at least one building.");
            }

            BuildingCount = buildingCount;
        }

        public int BuildingCount { get; }

        public int OwnedBy(Team team)
        {
            // A loop rather than LINQ: the HUD and the referee ask several times a frame.
            int count = 0;
            IReadOnlyList<ClaimedHouse> houses = _ledger.Houses;
            for (int i = 0; i < houses.Count; i++)
            {
                if (houses[i].IsOwnedBy(team))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Owned buildings as a fraction of all buildings, 0 to 1.</summary>
        public float ShareOf(Team team)
        {
            return OwnedBy(team) / (float)BuildingCount;
        }

        public bool OwnsEverything(Team team)
        {
            return OwnedBy(team) >= BuildingCount;
        }
    }
}
