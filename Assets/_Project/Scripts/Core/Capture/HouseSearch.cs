using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Capture
{
    /// <summary>Soldiers can search different rooms in any order. Each room pays its reward once.</summary>
    public sealed class HouseSearch
    {
        private readonly Dictionary<InteriorRoom, RoomSearch> _rooms = new Dictionary<InteriorRoom, RoomSearch>();
        private readonly RoomLoot _money;
        private readonly int _startingCash;
        private readonly IRandomSource _random;
        private float _rifleChance = StartHouseSettings.DefaultRifleChancePerRoom;
        private Wallet _wallet;
        private InteriorRoom _startingRoom;
        private Func<ISelectable, InteriorRoom> _occupiedRoom;
        private IReadOnlyDictionary<ISelectable, UnitCombat> _combat;

        public HouseSearch(BuildingInterior building, CaptureSettings capture, IRandomSource random)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            _money = new RoomLoot(capture, random);
            _startingCash = capture.LootMinMoney;
            _random = random;
            foreach (InteriorFloor floor in building.Floors)
            {
                for (int index = 0; index < floor.Rooms.Count; index++)
                {
                    var search = new RoomSearch(floor, index, capture.SearchSecondsPerRoom);
                    _rooms.Add(search.Room, search);
                }
            }
        }

        public int RoomCount => _rooms.Count;

        public int RoomsSearched { get; private set; }

        public HouseSearch WithRifles(StartHouseSettings settings)
        {
            _rifleChance = (settings ?? throw new ArgumentNullException(nameof(settings))).RifleChancePerRoom;
            return this;
        }

        public HouseSearch Watch(IReadOnlyDictionary<ISelectable, UnitCombat> combat, Func<ISelectable, InteriorRoom> occupiedRoom, Wallet wallet)
        {
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _occupiedRoom = occupiedRoom ?? throw new ArgumentNullException(nameof(occupiedRoom));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            return this;
        }

        public int SearchedOn(InteriorFloor floor)
        {
            return floor.Rooms.Count(room => _rooms[room].IsComplete);
        }

        public bool IsAvailable(InteriorRoom room)
        {
            RoomSearch search = _rooms[room];
            return !search.IsComplete && !search.IsSearching;
        }

        public HouseSearch StockStartingRoom(InteriorRoom room)
        {
            if (room == null || !_rooms.ContainsKey(room))
            {
                throw new ArgumentException("The starting room must belong to this house.", nameof(room));
            }

            _startingRoom = room;
            return this;
        }

        public bool HasStartingStash(RoomSearch search)
        {
            return _startingRoom != null && search.Room == _startingRoom && !search.IsComplete;
        }

        public bool IsArmed(ISelectable unit)
        {
            return _combat[unit].IsArmed;
        }

        public RoomSearch CurrentRoom(ISelectable unit)
        {
            if (unit == null || _combat == null || !_combat.ContainsKey(unit))
            {
                return null;
            }

            InteriorRoom room = _occupiedRoom(unit);
            return room == null ? null : _rooms[room];
        }

        public void Begin(ISelectable unit)
        {
            RoomSearch room = CurrentRoom(unit);
            if (room == null || room.IsComplete || room.IsSearching || !unit.Orders.IsIdle)
            {
                return;
            }

            room.Searcher = unit;
        }

        public void Tick(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            foreach (RoomSearch room in _rooms.Values)
            {
                if (room.IsSearching)
                {
                    Search(room, seconds);
                }
            }
        }

        private void Search(RoomSearch room, float seconds)
        {
            ISelectable unit = room.Searcher;
            if (CurrentRoom(unit) != room || !unit.Orders.IsIdle)
            {
                room.Searcher = null;
                return;
            }

            room.Advance(seconds);
            if (!room.IsComplete)
            {
                return;
            }

            room.Searcher = null;
            RoomsSearched++;
            Reward(room, _combat[unit]);
        }

        private void Reward(RoomSearch room, UnitCombat combat)
        {
            // A solo survivor who clears the entire house should always be able to leave armed.
            bool isStartingRoom = room.Room == _startingRoom;
            if (!combat.IsArmed && (isStartingRoom || RoomsSearched == RoomCount || _random.NextFloat() < _rifleChance))
            {
                room.FoundRifle = true;
                combat.Arm();
            }

            room.MoneyFound = isStartingRoom ? _startingCash : _money.Roll(room.Room.Kind);
            if (room.MoneyFound > 0)
            {
                _wallet.Deposit(room.MoneyFound);
            }
        }
    }
}
