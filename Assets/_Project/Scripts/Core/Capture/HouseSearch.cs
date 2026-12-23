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
        private readonly DelayedReports _reports = new DelayedReports();
        private OpeningTiming _timing;
        private Wallet _wallet;
        private readonly List<List<RoomSearch>> _roomsByFloor = new List<List<RoomSearch>>();
        private readonly List<FloorLayout> _layouts = new List<FloorLayout>();
        private ContainerPlacement _placement;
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

        /// <summary>A soldier took a knife from a container.</summary>
        public event Action KnifeFound;

        /// <summary>A search gave a soldier something (the knife aside); an empty first opening reports <see cref="FoundKind.Nothing"/>.</summary>
        public event Action<IReadOnlyList<FoundItem>> ItemsFound;

        public IEnumerable<RoomSearch> Rooms => _rooms.Values;

        public int RoomCount => _rooms.Count;

        public int RoomsSearched { get; private set; }

        public HouseSearch Stock(WalkableInterior interior, StartHouseSettings settings, Func<GridPosition, int, Vector3> point)
        {
            _placement = new ContainerPlacement(settings, point);
            InteriorRoom startingRoom = interior.StartingRoom;
            foreach (InteriorFloor floor in interior.Building.Floors)
            {
                FloorLayout layout = interior.LayoutOf(floor);
                var floorRooms = new List<RoomSearch>();
                _layouts.Add(layout);
                _roomsByFloor.Add(floorRooms);
                for (int index = 0; index < floor.Rooms.Count; index++)
                {
                    var room = new RoomSearch(floor, index, _placement.InRoom(layout, index));
                    floorRooms.Add(room);
                    bool isStart = room.Room == startingRoom;
                    if (isStart)
                    {
                        _start = room;
                    }
                    room.PlaceCash(isStart ? _startingCash : _money.Roll(room.Room.Kind));
                    if (_random.NextFloat() < settings.RifleChancePerRoom)
                    {
                        room.PlaceRifle();
                    }

                    _rooms.Add(room.Room, room);
                }
            }

            return this;
        }

        public HouseSearch WithSupplies()
        {
            _start.Drawer.Supplies.Knife = true;
            _start.Drawer.Supplies.Pocket = PackItem.Bottle;
            var otherRooms = _rooms.Values.Where(room => room != _start).ToList();
            if (otherRooms.Count == 0)
            {
                return this;
            }

            foreach (RoomSearch room in otherRooms)
            {
                room.Drawer.Supplies.Pocket = PackItem.Bandage;
                foreach (SearchContainer item in room.Containers.Where(item => item != room.Drawer))
                {
                    item.Supplies.Pocket = PackItem.Bottle;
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

        /// <summary>Lays a pile of loose planks in one room: the first soldier's source of wood for fortifying the front door.</summary>
        public HouseSearch WithWoodPile(int floorLevel, int roomIndex, int planks)
        {
            if (planks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(planks), planks, "Must be positive.");
            }

            RoomSearch room = _roomsByFloor[floorLevel][roomIndex];
            SearchContainer pile = _placement.WoodPileIn(_layouts[floorLevel], roomIndex);
            pile.Supplies.Planks = planks;
            room.Add(pile);
            return this;
        }

        public HouseSearch Watch(IReadOnlyDictionary<ISelectable, UnitCombat> combat, Func<ISelectable, InteriorRoom> occupiedRoom, Wallet wallet)
        {
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _occupiedRoom = occupiedRoom ?? throw new ArgumentNullException(nameof(occupiedRoom));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            return this;
        }

        /// <summary>
        /// From now on finds are reported once the hand has arrived and the drawer or doors are open, instead of at
        /// once. What the soldier takes is theirs straight away; only <see cref="ItemsFound"/> and
        /// <see cref="KnifeFound"/> wait, and need <see cref="Tick"/>.
        /// </summary>
        public HouseSearch RevealingAfter(OpeningTiming timing)
        {
            _timing = timing ?? throw new ArgumentNullException(nameof(timing));
            return this;
        }

        public void Tick(float deltaSeconds)
        {
            _reports.Tick(deltaSeconds);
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

        /// <summary>True when only things for the pack are left in an opened container and the unit's pack has no room.</summary>
        public bool IsBlockedByFullPack(ISelectable unit, SearchContainer item)
        {
            if (unit == null || _combat == null || !_combat.TryGetValue(unit, out UnitCombat combat) || combat.Gear == null)
            {
                return false;
            }

            ContainerSupplies supplies = item.Supplies;
            bool hasOnlyPackItems = supplies.Rounds == 0 && !supplies.Knife && !supplies.Pistol
                && (supplies.Planks > 0 || supplies.Pocket.HasValue);
            return item.IsOpen && hasOnlyPackItems && !combat.Gear.HasSpace;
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
                // Nothing has to open any more, so it takes the same time as picking up a pack.
                Collect(item.Supplies, combat.Gear, OpeningKind.Pack);
                Announce(item, false, OpeningKind.Pack);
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

            if (!combat.HasRifle && (room.HoldsRifle(item)))
            {
                item.FoundRifle = true;
                combat.Arm();
            }

            if (item.MoneyFound > 0)
            {
                _wallet.Deposit(item.MoneyFound);
            }

            ContainerOpened?.Invoke(item, opening);
            Collect(item.Supplies, combat.Gear, opening);
            Announce(item, true, opening);
            HandAction action = opening == OpeningKind.Forced ? HandAction.Force
                : item.IsCupboard ? HandAction.Reach : HandAction.PickUp;
            combat.UseHands(action, item.Centre);
            NoiseMade?.Invoke(unit.Position, noise);
        }

        private void Announce(SearchContainer item, bool isFirstOpening, OpeningKind opening)
        {
            List<FoundItem> finds = ContainerFinds.Of(item, isFirstOpening);
            if (finds.Count > 0)
            {
                Report(opening, () => ItemsFound?.Invoke(finds));
            }
        }

        private void Collect(ContainerSupplies supplies, SurvivorGear gear, OpeningKind opening)
        {
            supplies.Collect(gear);
            if (supplies.TookKnife)
            {
                Report(opening, () => KnifeFound?.Invoke());
            }
        }

        private void Report(OpeningKind opening, Action report)
        {
            _reports.After(_timing == null ? 0f : _timing.RevealSeconds(opening), report);
        }
    }
}
