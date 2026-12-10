using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Interiors;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// Searching and claiming for both teams. A team's units garrisoned in a building search it room by room (faster
    /// with more searchers) while no enemy is inside; a team set to <see cref="RequireSearchOrders"/> only does so once
    /// told to with <see cref="OrderSearch"/>. Each room may turn up money for that team. A team may claim a
    /// building once it has searched it fully, has a unit inside and no enemy is inside. When a house falls, every
    /// team has to search it again.
    /// </summary>
    public sealed class BuildingCapture : IClaimPermit
    {
        // An array, not an interface, so the per-frame loops over it allocate no enumerator.
        private static readonly Team[] Teams = (Team[])Enum.GetValues(typeof(Team));

        private readonly CaptureSettings _settings;
        private readonly IBuildingInteriors _interiors;
        private readonly IOccupantTeams _occupants;
        private readonly List<GarrisonBuilding> _buildings = new List<GarrisonBuilding>();
        private readonly Dictionary<(GarrisonBuilding, Team), BuildingSearch> _searches = new Dictionary<(GarrisonBuilding, Team), BuildingSearch>();
        private readonly HashSet<(GarrisonBuilding, Team)> _explored = new HashSet<(GarrisonBuilding, Team)>();
        private readonly Dictionary<Team, IVisibilityQuery> _sightByTeam = new Dictionary<Team, IVisibilityQuery>();
        private readonly Dictionary<Team, Wallet> _walletByTeam = new Dictionary<Team, Wallet>();
        private readonly HashSet<(GarrisonBuilding, Team)> _searchOrders = new HashSet<(GarrisonBuilding, Team)>();
        private readonly HashSet<Team> _teamsNeedingOrders = new HashSet<Team>();
        private HouseLedger _ledger;
        private RoomLoot _loot;

        public BuildingCapture(CaptureSettings settings, IBuildingInteriors interiors, IOccupantTeams occupants)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _interiors = interiors ?? throw new ArgumentNullException(nameof(interiors));
            _occupants = occupants ?? throw new ArgumentNullException(nameof(occupants));
            _loot = new RoomLoot(settings, new SystemRandomSource());
        }

        /// <summary>Raised when a team finishes a room, with the money it found there (0 for none).</summary>
        public event Action<GarrisonBuilding, Team, int> RoomSearched;

        /// <summary>The buildings this capture runs on; call once with every building teams can enter.</summary>
        public BuildingCapture Track(IEnumerable<GarrisonBuilding> buildings)
        {
            if (buildings == null)
            {
                throw new ArgumentNullException(nameof(buildings));
            }

            _buildings.AddRange(buildings);
            return this;
        }

        /// <summary>Lets claimed houses count as claimed, and makes a fallen house need a new search.</summary>
        public BuildingCapture WatchLedger(HouseLedger ledger)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            foreach (ClaimedHouse house in ledger.Houses)
            {
                WatchFall(house);
            }

            ledger.HouseCreated += WatchFall;
            return this;
        }

        /// <summary>A building the team sees counts as explored for it.</summary>
        public BuildingCapture WithSight(Team team, IVisibilityQuery sight)
        {
            _sightByTeam[team] = sight ?? throw new ArgumentNullException(nameof(sight));
            return this;
        }

        /// <summary>Where the team's room loot goes; without a wallet the team finds nothing.</summary>
        public BuildingCapture WithLootWallet(Team team, Wallet wallet)
        {
            _walletByTeam[team] = wallet ?? throw new ArgumentNullException(nameof(wallet));
            return this;
        }

        /// <summary>From now on the team's units only search a building after <see cref="OrderSearch"/> (the player's side).</summary>
        public BuildingCapture RequireSearchOrders(Team team)
        {
            _teamsNeedingOrders.Add(team);
            return this;
        }

        /// <summary>From now on the team's units search any building they are in on their own (an AI-commanded side).</summary>
        public BuildingCapture SearchWithoutOrders(Team team)
        {
            _teamsNeedingOrders.Remove(team);
            return this;
        }

        /// <summary>True when the team must still be told to search this building before its units inside start.</summary>
        public bool AwaitsSearchOrder(GarrisonBuilding building, Team team)
        {
            return _teamsNeedingOrders.Contains(team) && !_searchOrders.Contains((building, team));
        }

        /// <summary>True when an order would start a search now: units inside, not owned, not searched and not ordered yet.</summary>
        public bool CanOrderSearch(GarrisonBuilding building, Team team)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            return AwaitsSearchOrder(building, team)
                && UnitsInside(building, team) > 0
                && !IsOwnedBy(building, team)
                && !SearchOf(building, team).IsComplete;
        }

        /// <summary>
        /// Tells the team's units in the building to clear it room by room. The order stands until the search is done
        /// or the house falls, so units that leave and come back carry on. False when it can't be given now.
        /// </summary>
        public bool OrderSearch(GarrisonBuilding building, Team team)
        {
            if (!CanOrderSearch(building, team))
            {
                return false;
            }

            _searchOrders.Add((building, team));
            return true;
        }

        public BuildingCapture WithRandom(IRandomSource random)
        {
            _loot = new RoomLoot(_settings, random ?? throw new ArgumentNullException(nameof(random)));
            return this;
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            foreach (GarrisonBuilding building in _buildings)
            {
                foreach (Team team in Teams)
                {
                    Observe(building, team);
                    Search(building, team, deltaSeconds);
                }
            }
        }

        public BuildingSearch SearchOf(GarrisonBuilding building, Team team)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (!_searches.TryGetValue((building, team), out BuildingSearch search))
            {
                search = new BuildingSearch(RoomEffortsOf(_interiors.InteriorOf(building)));
                _searches.Add((building, team), search);
            }

            return search;
        }

        /// <summary>The building's floors and rooms; the same for every team.</summary>
        public BuildingInterior InteriorOf(GarrisonBuilding building)
        {
            return _interiors.InteriorOf(building ?? throw new ArgumentNullException(nameof(building)));
        }

        public int UnitsInside(GarrisonBuilding building, Team team)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            // A plain loop: this runs for every building and team every frame, and LINQ would allocate each time.
            IReadOnlyList<GarrisonSlot> slots = building.Slots;
            int count = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                GarrisonSlot slot = slots[i];
                if (slot.IsOccupied && _occupants.IsOnTeam(slot.Occupant, team))
                {
                    count++;
                }
            }

            return count;
        }

        public bool HasEnemiesInside(GarrisonBuilding building, Team team)
        {
            foreach (Team other in Teams)
            {
                if (other != team && UnitsInside(building, other) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public BuildingStatus StatusOf(GarrisonBuilding building, Team team)
        {
            if (IsOwnedBy(building, team))
            {
                return BuildingStatus.Claimed;
            }

            if (UnitsInside(building, team) > 0)
            {
                return BuildingStatus.Occupied;
            }

            return _explored.Contains((building, team)) || SearchOf(building, team).HasStarted
                ? BuildingStatus.Explored
                : BuildingStatus.Unknown;
        }

        public bool AllowsClaim(GarrisonBuilding building, Team team)
        {
            return SearchOf(building, team).IsComplete && UnitsInside(building, team) > 0 && !HasEnemiesInside(building, team);
        }

        private void Observe(GarrisonBuilding building, Team team)
        {
            if (_sightByTeam.TryGetValue(team, out IVisibilityQuery sight) && sight.IsVisible(building.Entrance))
            {
                _explored.Add((building, team));
            }
        }

        private void Search(GarrisonBuilding building, Team team, float deltaSeconds)
        {
            int searchers = Math.Min(UnitsInside(building, team), _settings.MaxSearchers);
            if (searchers == 0 || AwaitsSearchOrder(building, team) || IsOwnedBy(building, team) || HasEnemiesInside(building, team))
            {
                return;
            }

            BuildingSearch search = SearchOf(building, team);
            if (search.IsComplete)
            {
                return;
            }

            float speed = 1f + (_settings.SpeedSharePerExtraSearcher * (searchers - 1));
            int finished = search.Advance(deltaSeconds * speed / _settings.SearchSecondsPerRoom);
            IReadOnlyList<InteriorRoom> rooms = _interiors.InteriorOf(building).Rooms;
            for (int room = search.RoomsSearched - finished; room < search.RoomsSearched; room++)
            {
                PayLoot(building, team, rooms[room].Kind);
            }
        }

        private static float[] RoomEffortsOf(BuildingInterior interior)
        {
            var efforts = new float[interior.RoomCount];
            for (int room = 0; room < efforts.Length; room++)
            {
                efforts[room] = interior.Rooms[room].Kind.SearchTimeMultiplier;
            }

            return efforts;
        }

        private void PayLoot(GarrisonBuilding building, Team team, RoomKind kind)
        {
            int money = _walletByTeam.TryGetValue(team, out Wallet wallet) ? _loot.Roll(kind) : 0;
            if (money > 0)
            {
                wallet.Deposit(money);
            }

            RoomSearched?.Invoke(building, team, money);
        }

        private bool IsOwnedBy(GarrisonBuilding building, Team team)
        {
            return _ledger != null && _ledger.TryGetHouse(building, out ClaimedHouse house) && house.IsAlive && house.IsOwnedBy(team);
        }

        private void WatchFall(ClaimedHouse house)
        {
            house.Died += () => ForgetSearches(house.Building);
        }

        private void ForgetSearches(GarrisonBuilding building)
        {
            foreach (Team team in Teams)
            {
                _searches.Remove((building, team));
                _searchOrders.Remove((building, team));
            }
        }
    }
}
