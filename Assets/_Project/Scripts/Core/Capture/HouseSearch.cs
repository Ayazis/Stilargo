using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Capture
{
    /// <summary>Approaching a container never opens it. The player commits to making noise at arm's reach.</summary>
    public sealed class HouseSearch
    {
        private readonly Dictionary<InteriorRoom, RoomSearch> _rooms = new Dictionary<InteriorRoom, RoomSearch>();
        private readonly RoomLoot _money;
        private readonly int _startingCash;
        private readonly IRandomSource _random;
        private Wallet _wallet;
        private RoomSearch _start;
        private Func<ISelectable, InteriorRoom> _occupiedRoom;
        private IReadOnlyDictionary<ISelectable, UnitCombat> _combat;

        public HouseSearch(CaptureSettings capture, IRandomSource random)
        {
            _money = new RoomLoot(capture, random);
            _startingCash = capture.LootMinMoney;
            _random = random;
        }

        public event Action<Vector3, float> NoiseMade;

        public event Action<SearchContainer, OpeningKind> ContainerOpened;

        public IEnumerable<RoomSearch> Rooms => _rooms.Values;

        public int RoomCount => _rooms.Count;

        public int RoomsSearched { get; private set; }

        public HouseSearch Stock(WalkableInterior interior, StartHouseSettings settings, Func<GridPosition, int, Vector3> point)
        {
            var placement = new ContainerPlacement(settings, point);
            InteriorRoom startingRoom = interior.StartingRoom;
            foreach (InteriorFloor floor in interior.Building.Floors)
            {
                for (int index = 0; index < floor.Rooms.Count; index++)
                {
                    var room = new RoomSearch(floor, index, placement.InRoom(interior.LayoutOf(floor), index));
                    bool isStart = room.Room == startingRoom;
                    if (isStart)
                    {
                        _start = room;
                    }
                    room.PlaceCash(isStart ? _startingCash : _money.Roll(room.Room.Kind));
                    if (isStart || _random.NextFloat() < settings.RifleChancePerRoom)
                    {
                        room.PlaceRifle();
                    }

                    _rooms.Add(room.Room, room);
                }
            }

            return this;
        }

        public HouseSearch WithSupplies(GearSettings settings)
        {
            _start.Drawer.Supplies.Knife = true;
            _start.Drawer.Supplies.Pocket = PackItem.Bottle;
            _start.GunCache.Supplies.Rounds = settings.Magazine;
            var otherRooms = _rooms.Values.Where(room => room != _start).ToList();
            if (otherRooms.Count == 0)
            {
                return this;
            }

            int pistolRoom = Math.Min(otherRooms.Count - 1, (int)(_random.NextFloat() * otherRooms.Count));
            otherRooms[pistolRoom].Drawer.Supplies.Pistol = true;
            foreach (RoomSearch room in otherRooms)
            {
                room.Drawer.Supplies.Pocket = PackItem.Bandage;
                foreach (SearchContainer item in room.Containers.Where(item => item != room.Drawer))
                {
                    if (item.IsCupboard || item == room.GunCache)
                    {
                        item.Supplies.Rounds = settings.Magazine;
                    }
                    else
                    {
                        item.Supplies.Pocket = PackItem.Bottle;
                    }
                }
            }

            return this;
        }

        /// <summary>
        /// Swaps bottles in low chests outside the start room for planks by chance, then tops up in room order so
        /// the house always holds at least one barricade's worth.
        /// </summary>
        public HouseSearch WithPlanks(DoorSettings doors)
        {
            if (doors == null)
            {
                throw new ArgumentNullException(nameof(doors));
            }

            List<SearchContainer> chests = _rooms.Values.Where(room => room != _start)
                .SelectMany(room => room.Containers)
                .Where(item => item.Supplies.Pocket == PackItem.Bottle)
                .ToList();
            int planks = 0;
            foreach (SearchContainer chest in chests.Where(chest => _random.NextFloat() < doors.PlankChancePerChest))
            {
                chest.Supplies.Pocket = PackItem.Plank;
                planks++;
            }

            foreach (SearchContainer chest in chests.Where(chest => chest.Supplies.Pocket == PackItem.Bottle).Take(Math.Max(0, doors.PlanksPerBarricade - planks)))
            {
                chest.Supplies.Pocket = PackItem.Plank;
            }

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
            return !_rooms[room].IsComplete;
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

        public void Interact(ISelectable unit, SearchContainer item)
        {
            RoomSearch room = CurrentRoom(unit);
            if (room == null || !room.Containers.Contains(item) || item.IsEmpty || !unit.Orders.IsIdle)
            {
                return;
            }

            if (!item.InReach(unit.Position))
            {
                unit.Orders.MoveTo(item.Approach);
                return;
            }

            UnitCombat combat = _combat[unit];
            if (item.IsOpen)
            {
                room.Revisit(item);
                item.Supplies.Collect(combat.Gear);
                combat.UseHands(HandAction.PickUp, item.Centre);
                return;
            }

            float noise = item.NoiseMetres;
            OpeningKind opening = item.Opening;
            room.Open(item);
            if (room.IsComplete)
            {
                RoomsSearched++;
            }

            if (!combat.HasRifle && (room.HoldsRifle(item) || RoomsSearched == RoomCount))
            {
                item.FoundRifle = true;
                combat.Arm();
            }

            if (item.MoneyFound > 0)
            {
                _wallet.Deposit(item.MoneyFound);
            }

            ContainerOpened?.Invoke(item, opening);
            item.Supplies.Collect(combat.Gear);
            HandAction action = opening == OpeningKind.Forced ? HandAction.Force
                : item.IsCupboard ? HandAction.Reach : HandAction.PickUp;
            combat.UseHands(action, item.Centre);
            NoiseMade?.Invoke(unit.Position, noise);
        }
    }
}
