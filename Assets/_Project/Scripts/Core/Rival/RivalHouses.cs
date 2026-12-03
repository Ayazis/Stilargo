using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The houses the rival cares about: the player's to raid, its own to hold, fallen ones to confiscate and empty
    /// buildings to claim.
    /// </summary>
    public sealed class RivalHouses
    {
        private readonly IReadOnlyList<GarrisonBuilding> _buildings;

        /// <param name="buildings">Every building a team can enter and claim.</param>
        public RivalHouses(HouseClaim playerHouses, HouseClaim ownHouses, IReadOnlyList<GarrisonBuilding> buildings)
        {
            PlayerHouses = playerHouses ?? throw new ArgumentNullException(nameof(playerHouses));
            OwnHouses = ownHouses ?? throw new ArgumentNullException(nameof(ownHouses));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            if (playerHouses.Team == ownHouses.Team)
            {
                throw new ArgumentException("The rival's houses must belong to another team than the player's.", nameof(ownHouses));
            }

            if (playerHouses.Ledger != ownHouses.Ledger)
            {
                throw new ArgumentException("Both teams must share one house ledger.", nameof(ownHouses));
            }
        }

        /// <summary>Every building a team can enter and claim.</summary>
        public IReadOnlyList<GarrisonBuilding> Buildings => _buildings;

        public HouseClaim PlayerHouses { get; }

        public HouseClaim OwnHouses { get; }

        /// <summary>Every house either team has ever claimed.</summary>
        public IReadOnlyList<ClaimedHouse> Ledger => OwnHouses.Ledger.Houses;

        /// <summary>The rival's base: its oldest standing house, or null while it owns none.</summary>
        public ClaimedHouse OwnBase => OwnHouses.Houses.FirstOrDefault(house => house.IsAlive);

        /// <summary>True while the house belongs to the player and still stands, so a raid on it goes on.</summary>
        public bool IsRaidable(ClaimedHouse house)
        {
            return house != null && house.IsAlive && house.IsOwnedBy(PlayerHouses.Team);
        }

        /// <summary>True while the rival could claim the house: it is unoccupied or a ruin.</summary>
        public bool IsConfiscatable(ClaimedHouse house)
        {
            return house != null && house.IsClaimableBy(OwnHouses.Team);
        }

        /// <summary>True when the building is free, or a ruin, for the rival to take, searched or not.</summary>
        public bool CanTake(GarrisonBuilding building)
        {
            return OwnHouses.CanTake(building);
        }

        /// <summary>True when the rival may claim the building now: free to take and fully searched with nobody hostile inside.</summary>
        public bool CanClaim(GarrisonBuilding building)
        {
            return OwnHouses.CanClaim(building);
        }

        /// <summary>Claims the building for the rival; false when it is not free to take or not searched yet.</summary>
        public bool TryClaim(GarrisonBuilding building)
        {
            return OwnHouses.TryClaim(building);
        }

        /// <summary>
        /// The building nobody has ever claimed that lies nearest to <paramref name="from"/> within the radius, so the
        /// rival settles close to home instead of in the player's streets.
        /// </summary>
        public bool TryFindFreeBuildingNear(Vector3 from, float radiusMetres, out GarrisonBuilding building)
        {
            HouseLedger ledger = OwnHouses.Ledger;
            building = _buildings
                .Where(candidate => !ledger.TryGetHouse(candidate, out _))
                .Where(candidate => GroundDistance.Between(from, candidate.Entrance) <= radiusMetres)
                .OrderBy(candidate => GroundDistance.Between(from, candidate.Entrance))
                .FirstOrDefault();
            return building != null;
        }
    }
}
