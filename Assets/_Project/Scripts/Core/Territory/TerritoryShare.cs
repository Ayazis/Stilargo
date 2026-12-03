using System;
using System.Linq;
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
            return _ledger.Houses.Count(house => house.IsOwnedBy(team));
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
