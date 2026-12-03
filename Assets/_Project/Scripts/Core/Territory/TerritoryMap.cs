using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Territory
{
    /// <summary>
    /// Who holds which block and which owned houses are connected. A block is fully owned when one team owns every
    /// standing building in it. A house is connected when its block can be reached from the owner's base block by
    /// stepping only through neighbouring blocks where that team owns at least one building. The answers are worked
    /// out again only after a house changed hands.
    /// </summary>
    public sealed class TerritoryMap
    {
        private readonly TerritoryBlocks _blocks;
        private readonly HouseLedger _ledger;
        private readonly Dictionary<Team, HouseClaim> _claims = new Dictionary<Team, HouseClaim>();
        private readonly Dictionary<Team, HashSet<int>> _connectedBlocks = new Dictionary<Team, HashSet<int>>();
        private Team?[] _fullOwners;
        private bool _isOutdated = true;

        public TerritoryMap(TerritoryBlocks blocks, HouseLedger ledger)
        {
            _blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            foreach (ClaimedHouse house in ledger.Houses)
            {
                Watch(house);
            }

            ledger.HouseCreated += Watch;
        }

        public TerritoryBlocks Blocks => _blocks;

        /// <summary>Lets the map find the team's base; every team that owns houses must be tracked.</summary>
        public void TrackBase(HouseClaim claim)
        {
            if (claim == null)
            {
                throw new ArgumentNullException(nameof(claim));
            }

            if (claim.Ledger != _ledger)
            {
                throw new ArgumentException("The claim keeps its houses on another ledger.", nameof(claim));
            }

            _claims[claim.Team] = claim;
            _isOutdated = true;
        }

        /// <summary>The team that owns every standing building in the block, or null when no team does.</summary>
        public Team? FullOwnerOf(int block)
        {
            Refresh();
            return _fullOwners[block];
        }

        public int FullBlockCount(Team team)
        {
            Refresh();
            return _fullOwners.Count(owner => owner == team);
        }

        /// <summary>True when the building stands in a block that is fully owned by the building's own owner.</summary>
        public bool IsInOwnersFullBlock(GarrisonBuilding building)
        {
            Team? owner = OwnerOf(building);
            return owner != null && FullOwnerOf(_blocks.BlockOf(building)) == owner;
        }

        /// <summary>True when the house is owned and linked to its owner's base through owned blocks.</summary>
        public bool IsConnected(ClaimedHouse house)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            if (house.Owner == null)
            {
                return false;
            }

            Refresh();
            return _connectedBlocks[house.Owner.Value].Contains(_blocks.BlockOf(house.Building));
        }

        private void Watch(ClaimedHouse house)
        {
            house.OwnerChanged += _ => _isOutdated = true;
            _isOutdated = true;
        }

        private void Refresh()
        {
            if (!_isOutdated)
            {
                return;
            }

            _fullOwners = Enumerable.Range(0, _blocks.Count).Select(FindFullOwner).ToArray();
            foreach (Team team in Enum.GetValues(typeof(Team)))
            {
                _connectedBlocks[team] = FindConnectedBlocks(team);
            }

            _isOutdated = false;
        }

        private Team? FindFullOwner(int block)
        {
            // A lone building is not a block worth a bonus.
            IReadOnlyList<GarrisonBuilding> buildings = _blocks.BuildingsIn(block);
            if (!_blocks.IsTownBlock(block) || buildings.Count == 0)
            {
                return null;
            }

            Team? owner = OwnerOf(buildings[0]);
            return buildings.All(building => OwnerOf(building) == owner) ? owner : null;
        }

        // A breadth-first walk from the base block through blocks where the team owns at least one building.
        private HashSet<int> FindConnectedBlocks(Team team)
        {
            var connected = new HashSet<int>();
            ClaimedHouse baseHouse = BaseOf(team);
            if (baseHouse == null)
            {
                return connected;
            }

            var held = new HashSet<int>(_ledger.Houses.Where(house => house.IsOwnedBy(team)).Select(house => _blocks.BlockOf(house.Building)));
            var frontier = new Queue<int>();
            int baseBlock = _blocks.BlockOf(baseHouse.Building);
            connected.Add(baseBlock);
            frontier.Enqueue(baseBlock);
            while (frontier.Count > 0)
            {
                foreach (int neighbour in _blocks.NeighboursOf(frontier.Dequeue()))
                {
                    if (held.Contains(neighbour) && connected.Add(neighbour))
                    {
                        frontier.Enqueue(neighbour);
                    }
                }
            }

            return connected;
        }

        private ClaimedHouse BaseOf(Team team)
        {
            bool ownsAny = _ledger.Houses.Any(house => house.IsOwnedBy(team));
            if (!_claims.TryGetValue(team, out HouseClaim claim))
            {
                if (ownsAny)
                {
                    throw new InvalidOperationException($"{team} owns houses but its claim is not tracked; call {nameof(TrackBase)} first.");
                }

                return null;
            }

            return claim.House;
        }

        /// <summary>The team that owns the building while it stands, or null.</summary>
        public Team? OwnerOf(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            return _ledger.TryGetHouse(building, out ClaimedHouse house) ? house.Owner : null;
        }
    }
}
