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
using Stilargo.Core.Scenarios;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// The containers of every house that can be walked into. Approaching a container never opens it. The player commits to
    /// making noise at arm's reach. Unless a member says otherwise, rooms and floors are those of the start house.
    /// </summary>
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
        private Func<ISelectable, bool> _canForceLocks = unit => true;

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

        /// <summary>Raised with what a found note says, when the finds are reported.</summary>
        public event Action<string> NoteFound;

        /// <summary>A search gave a soldier something (the knife aside); an empty first opening reports <see cref="FoundKind.Nothing"/>.</summary>
        public event Action<IReadOnlyList<FoundItem>> ItemsFound;

        /// <summary>Reports something picked up outside any container the way a search reports its finds.</summary>
        public void Announce(FoundItem find)
        {
            ItemsFound?.Invoke(new[] { find });
        }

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
                _layouts.Add(layout);
                _roomsByFloor.Add(AddRooms(floor, layout, (_placement, settings.RifleChancePerRoom, startingRoom)));
            }

            _start = _rooms[startingRoom];
            return this;
        }

        /// <summary>
        /// Adds another house: every room holds money, and <paramref name="stock"/> is spread at random over all its
        /// containers. The start house's own supplies never end up in it.
        /// </summary>
        public HouseSearch AlsoStock(WalkableInterior interior, HouseStock stock, ContainerPlacement placement)
        {
            if (interior == null || stock == null || placement == null)
            {
                throw new ArgumentNullException(interior == null ? nameof(interior) : stock == null ? nameof(stock) : nameof(placement));
            }

            List<SearchContainer> containers = interior.Building.Floors
                .SelectMany(floor => AddRooms(floor, interior.LayoutOf(floor), (placement, 0f, null)))
                .SelectMany(room => room.Containers)
                .OrderBy(_ => _random.NextFloat())
                .ToList();
            List<PackItem> items = Enumerable.Repeat(PackItem.Bandage, stock.Bandages)
                .Concat(Enumerable.Repeat(PackItem.Bottle, stock.Bottles))
                .Concat(Enumerable.Repeat(PackItem.Plank, stock.Planks))
                .ToList();
            if (items.Count > containers.Count)
            {
                throw new InvalidOperationException($"A house with {containers.Count} containers can't hold {items.Count} things; stock it with less.");
            }

            for (int index = 0; index < items.Count; index++)
            {
                containers[index].Supplies.Pocket = items[index];
            }

            return this;
        }

        /// <summary>The rooms on the ground floor of any stocked house, in the order of their numbers.</summary>
        public IReadOnlyList<RoomSearch> GroundRoomsOf(WalkableInterior interior)
        {
            return (interior ?? throw new ArgumentNullException(nameof(interior))).Building.Floors[0].Rooms.Select(room => _rooms[room]).ToList();
        }

        /// <summary>
        /// Hides a scenario's extra find in the first piece of furniture of its room that has nothing of that kind yet.
        /// </summary>
        public HouseSearch WithHidden(WalkableInterior interior, HiddenFind find)
        {
            IReadOnlyList<InteriorFloor> floors = (interior ?? throw new ArgumentNullException(nameof(interior))).Building.Floors;
            if (find.Floor >= floors.Count || find.RoomNumber > floors[find.Floor].Rooms.Count)
            {
                throw new InvalidOperationException($"There is no room {find.RoomNumber} on floor {find.Floor} to hide something in.");
            }

            RoomSearch room = _rooms[floors[find.Floor].Rooms[find.RoomNumber - 1]];
            ContainerSupplies supplies = room.Containers
                .Where(item => !item.IsPack && !item.IsLocked)
                .Select(item => item.Supplies)
                .FirstOrDefault(place => IsFreeFor(place, find))
                ?? throw new InvalidOperationException($"Room {find.RoomNumber} on floor {find.Floor} has no furniture left to hide something in.");
            supplies.Note = find.Note ?? supplies.Note;
            supplies.Pocket = find.Item ?? supplies.Pocket;
            supplies.Rounds += find.Rounds;
            return this;
        }

        private static bool IsFreeFor(ContainerSupplies place, HiddenFind find)
        {
            return find.Note != null ? place.Note == null : !find.Item.HasValue || !place.Pocket.HasValue;
        }

        private IEnumerable<RoomSearch> StartHouseRooms => _roomsByFloor.SelectMany(floor => floor);

        private List<RoomSearch> AddRooms(InteriorFloor floor, FloorLayout layout, (ContainerPlacement Placement, float RifleChance, InteriorRoom StartingRoom) house)
        {
            var added = new List<RoomSearch>();
            for (int index = 0; index < floor.Rooms.Count; index++)
            {
                var room = new RoomSearch(floor, index, house.Placement.InRoom(layout, index));
                room.PlaceCash(room.Room == house.StartingRoom ? _startingCash : _money.Roll(room.Room.Kind));
                if (_random.NextFloat() < house.RifleChance)
                {
                    room.PlaceRifle();
                }

                _rooms.Add(room.Room, room);
                added.Add(room);
            }

            return added;
        }

        public HouseSearch WithSupplies()
        {
            _start.Drawer.Supplies.Knife = true;
            _start.Drawer.Supplies.Pocket = PackItem.Bottle;
            var otherRooms = StartHouseRooms.Where(room => room != _start).ToList();
            if (otherRooms.Count == 0)
            {
                return this;
            }

            foreach (RoomSearch room in otherRooms)
            {
                room.Drawer.Supplies.Pocket = PackItem.Bandage;
                PutBottlesBesideDrawer(room);
            }

            return this;
        }

        /// <summary>
        /// Instead of <see cref="WithSupplies"/>: bandages and knife lie only in the ground-floor rooms named. The
        /// bandages lie in plain sight; the knife's cupboard is locked, with its key beside them. Bottles lie where they always do.
        /// </summary>
        public HouseSearch WithFixedFinds(FixedFinds finds)
        {
            if (finds == null)
            {
                throw new ArgumentNullException(nameof(finds));
            }

            RoomSearch bandageRoom = GroundRoom(finds.BandageRoomNumber);
            RoomSearch knifeRoom = GroundRoom(finds.KnifeRoomNumber);
            SearchContainer cupboard = knifeRoom.Containers.FirstOrDefault(item => item.IsCupboard)
                ?? throw new InvalidOperationException($"Ground-floor room {finds.KnifeRoomNumber} has no cupboard to lock the knife in; choose another room.");
            _start.Drawer.Supplies.Pocket = PackItem.Bottle;
            foreach (RoomSearch room in StartHouseRooms.Where(room => room != _start))
            {
                PutBottlesBesideDrawer(room);
            }

            SearchContainer furniture = ContainerPlacement.FurthestFromDoors(_layouts[0], finds.BandageRoomNumber - 1, bandageRoom.Containers);
            SearchContainer bandages = furniture.OnTop();
            bandages.Supplies.Pocket = PackItem.Bandage;
            bandages.HoldKeyTo(cupboard);
            bandageRoom.Add(bandages);
            cupboard.Supplies.Pocket = null;
            cupboard.Supplies.Knife = true;
            return this;
        }

        /// <summary>Locks a door and hides its key in one container.</summary>
        public HouseSearch WithDoorKeyIn(SearchContainer container, Door door)
        {
            if (container == null)
            {
                throw new ArgumentNullException(nameof(container));
            }

            container.DoorKey = door ?? throw new ArgumentNullException(nameof(door));
            door.Lock();
            return this;
        }

        /// <summary>Puts a scenario's medicine in plain sight on top of one piece of furniture.</summary>
        public HouseSearch WithMedicineOn(RoomSearch room, SearchContainer furniture)
        {
            if (room == null || furniture == null)
            {
                throw new ArgumentNullException(room == null ? nameof(room) : nameof(furniture));
            }

            SearchContainer medicine = furniture.OnTop();
            medicine.Supplies.Medicine = true;
            room.Add(medicine);
            return this;
        }

        /// <summary>Who is strong enough to force a lock; everybody without this.</summary>
        public HouseSearch WithForcingBy(Func<ISelectable, bool> canForceLocks)
        {
            _canForceLocks = canForceLocks ?? throw new ArgumentNullException(nameof(canForceLocks));
            return this;
        }

        public bool CanForceLocks(ISelectable unit)
        {
            return _canForceLocks(unit);
        }

        private RoomSearch GroundRoom(int number)
        {
            List<RoomSearch> ground = _roomsByFloor[0];
            return number <= ground.Count
                ? ground[number - 1]
                : throw new InvalidOperationException($"The ground floor has no room {number}; it has {ground.Count}.");
        }

        private static void PutBottlesBesideDrawer(RoomSearch room)
        {
            foreach (SearchContainer item in room.Containers.Where(item => item != room.Drawer))
            {
                item.Supplies.Pocket = PackItem.Bottle;
            }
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

            List<SearchContainer> chests = StartHouseRooms.Where(room => room != _start)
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

            if (item.IsLocked && !_canForceLocks(unit))
            {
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
            item.HandOverKey();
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

            if (supplies.TookNote != null)
            {
                string note = supplies.TookNote;
                Report(opening, () => NoteFound?.Invoke(note));
            }
        }

        private void Report(OpeningKind opening, Action report)
        {
            _reports.After(_timing == null ? 0f : _timing.RevealSeconds(opening), report);
        }
    }
}
