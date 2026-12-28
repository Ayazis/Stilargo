using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Economy;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Interiors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Capture
{
    public sealed class HouseSearchTests
    {
        private const int SeedsTried = 50;
        private FakeSelectable _unit;
        private UnitCombat _combat;
        private Wallet _wallet;
        private WalkableInterior _interior;
        private InteriorRoom _occupied;
        private HouseSearch _house;
        private UnitSelection _selection;
        private RoomSearchMenu _menu;
        private SearchContainer _drawer;
        private SearchContainer _cupboard;
        private List<float> _sounds;

        [SetUp]
        public void SetUp()
        {
            var area = new GridRect(new GridPosition(0, 0), 16, 16);
            var hall = new LayoutRoom(area, new RoomKind("Hall", "Hall"));
            var bedroom = new LayoutRoom(area, new RoomKind("Bedroom", "Bedroom").WithLoot(1f, 2f));
            var ground = new FloorLayout(0, area, new[] { hall }).WithFurniture(new[]
            {
                new FurniturePiece(new GridRect(area.Min, 2, 2), FurnitureHeight.Low),
                new FurniturePiece(new GridRect(new GridPosition(14, 14), 2, 2), FurnitureHeight.Tall)
            });
            var upper = new FloorLayout(1, area, new[] { bedroom });
            var door = new WallPiece(new WallLine(area.Min, 2, WallAxis.AlongX), WallPieceKind.Door);
            var layout = new InteriorLayout(new[] { ground, upper }, door, hall);
            _interior = new WalkableInterior(layout, InteriorTestKit.Settings().FloorNames);
            _unit = new FakeSelectable(Vector3.Zero);
            _selection = new UnitSelection();
            _selection.Add(new[] { _unit });
            _combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            _combat.Disarm();
            _wallet = new Wallet();
            _occupied = _interior.StartingRoom;
            var capture = new CaptureSettings().WithLoot(1f, 10, 10);
            var units = new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } };
            _house = new HouseSearch(capture, new FakeRandomSource(0.5f))
                .Stock(_interior, new StartHouseSettings().WithRifleChance(1f).WithSearchNoise(2, 5, 12), Point)
                .Watch(units, unit => _occupied, _wallet);
            _menu = new RoomSearchMenu(_selection, _house);
            _drawer = _menu.Room.Containers.First();
            _cupboard = _menu.Room.Containers.Last();
            _sounds = new List<float>();
            _house.NoiseMade += (point, radius) => _sounds.Add(radius);
        }

        private static Vector3 Point(GridPosition cell, int level)
        {
            return new Vector3((cell.X + 0.5f) * 0.5f, level * 3.5f, (cell.Y + 0.5f) * 0.5f);
        }

        private void Open(SearchContainer item)
        {
            _unit.Position = item.Approach;
            _menu.Interact(item);
        }

        [Test]
        public void HandActionsStartOnContactAndFaceTheOpenedContainer()
        {
            var gestures = new List<(HandAction Action, Vector3 Target)>();
            _combat.HandsUsed += (action, point) => gestures.Add((action, point));
            _menu.Interact(_cupboard);
            Assert.IsEmpty(gestures);
            _unit.FakeOrders.MoveTargets.Clear();
            Open(_drawer);
            Open(_drawer);
            Open(_cupboard);
            CollectionAssert.AreEqual(new[]
            {
                (HandAction.PickUp, _drawer.Centre),
                (HandAction.Reach, _cupboard.Centre)
            }, gestures);
        }

        [Test]
        public void ApproachOnlyWalksAndArrivalRequiresAnExplicitChoice()
        {
            Assert.AreEqual(_cupboard.Approach, _menu.NoiseOrigin(_cupboard));
            StringAssert.Contains("Noise", _menu.ButtonText(_cupboard));
            StringAssert.DoesNotContain("Walk to", _menu.ButtonText(_cupboard));
            _menu.Interact(_cupboard);
            Assert.AreEqual(_cupboard.Approach, _unit.FakeOrders.MoveTargets.Single());
            _unit.Position = _cupboard.Approach;
            _menu.Interact(_cupboard);
            _unit.FakeOrders.MoveTargets.Clear();
            _unit.Position += new Vector3(0.1f, 0.9f, 0f);
            Assert.AreEqual(_cupboard.Approach + Vector3.UnitX * 0.1f, _menu.NoiseOrigin(_cupboard));
            Assert.IsFalse(_cupboard.IsOpen);
            Assert.IsEmpty(_sounds);
            Assert.AreEqual(0, _wallet.Balance);
            StringAssert.Contains("Force", _menu.ButtonText(_cupboard));
            StringAssert.Contains("key", _menu.DetailText(_cupboard));
            Assert.IsEmpty(_menu.DetailText(_drawer));
            StringAssert.Contains("12 m", _menu.ButtonText(_cupboard));
        }

        [Test]
        public void DrawerFirstUnlocksCupboardAndEachRewardAndNoiseHappensOnce()
        {
            var found = new List<FoundKind>();
            _house.ItemsFound += items => found.AddRange(items.Select(item => item.Kind));
            Open(_drawer);
            Open(_drawer);
            Assert.IsTrue(_drawer.FoundKey);
            Assert.IsFalse(_cupboard.IsLocked);
            Assert.IsFalse(_combat.IsArmed);
            Assert.AreEqual(0, _house.RoomsSearched);
            CollectionAssert.Contains(found, FoundKind.Key);
            Open(_cupboard);
            Open(_cupboard);
            Assert.IsTrue(_combat.IsArmed);
            Assert.AreEqual(10, _wallet.Balance);
            Assert.AreEqual(1, _house.RoomsSearched);
            CollectionAssert.AreEqual(new[] { 2f, 5f }, _sounds);
            CollectionAssert.Contains(found, FoundKind.Rifle);
        }

        [Test]
        public void TakingTheKnifeAndBottleFromTheStartDrawerLeavesNothingMoreToTake()
        {
            var gear = new SurvivorGear(new GearSettings());
            _combat.Carry(gear);
            _house.WithSupplies();
            var found = new List<FoundKind>();
            _house.ItemsFound += items => found.AddRange(items.Select(item => item.Kind));

            Open(_drawer);

            Assert.IsTrue(gear.HasKnife);
            Assert.AreEqual(1, gear.Bottles);
            Assert.IsTrue(_drawer.IsEmpty);
            Assert.AreEqual("Searched", _menu.ButtonText(_drawer));
            CollectionAssert.Contains(found, FoundKind.Bottle);
            CollectionAssert.DoesNotContain(found, FoundKind.Nothing);
        }

        [Test]
        public void ARevisitThatTakesNothingAnnouncesNothing()
        {
            var gear = new SurvivorGear(new GearSettings().WithEquipment(1, 3, 10));
            _combat.Carry(gear);
            _house.WithSupplies();
            gear.TryPack(PackItem.Bottle);
            Open(_drawer);
            var found = new List<FoundKind>();
            _house.ItemsFound += items => found.AddRange(items.Select(item => item.Kind));

            Open(_drawer);

            CollectionAssert.IsEmpty(found);
            StringAssert.Contains("Bottle", _menu.ButtonText(_drawer));
        }

        [Test]
        public void FixedFindsLockTheKnifeAwayUntilTheBandagesAreFound()
        {
            HouseSearch house = HouseWithThreeRooms(out Dictionary<int, InteriorRoom> rooms);
            var gear = new SurvivorGear(new GearSettings());
            _combat.Carry(gear);
            bool isStrong = false;
            house.WithFixedFinds(new FixedFinds(2, 3)).WithForcingBy(unit => isStrong).Watch(
                new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } }, unit => _occupied, _wallet);
            _menu = new RoomSearchMenu(_selection, house);

            _occupied = rooms[3];
            SearchContainer cupboard = _menu.Room.Containers.Single(item => item.IsCupboard);
            Open(cupboard);
            Assert.IsFalse(cupboard.IsOpen);
            Assert.AreEqual("Locked", _menu.ButtonText(cupboard));
            StringAssert.Contains("another room", _menu.DetailText(cupboard));

            _occupied = rooms[2];
            SearchContainer bandages = _menu.Room.Containers.Single(item => item.Supplies.Pocket == PackItem.Bandage);
            Assert.IsTrue(bandages.IsInPlainSight);
            Assert.AreEqual(FurnitureHeight.Low, bandages.LiesOn.Height);
            Assert.AreEqual(new GridPosition(20, 14), bandages.LiesOn.Area.Min);
            StringAssert.StartsWith("Take the bandages", _menu.ButtonText(bandages));
            Open(bandages);
            Assert.IsTrue(bandages.FoundKey);
            Assert.IsTrue(bandages.IsEmpty);
            Assert.AreEqual(1, gear.Bandages);

            _occupied = rooms[3];
            Open(cupboard);
            Assert.IsTrue(gear.HasKnife);
        }

        [Test]
        public void AHiddenNoteIsReadOnceAndTakesNoSpace()
        {
            HouseSearch house = HouseWithThreeRooms(out Dictionary<int, InteriorRoom> rooms, out WalkableInterior interior);
            var gear = new SurvivorGear(new GearSettings());
            _combat.Carry(gear);
            house.WithHidden(interior, HiddenFind.OfNote(false, 0, 2, "Mind the door."))
                .WithHidden(interior, HiddenFind.OfRounds(false, 0, 2, 3))
                .Watch(new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } }, unit => _occupied, _wallet);
            _menu = new RoomSearchMenu(_selection, house);
            var notes = new NoteReader(house);
            _occupied = rooms[2];

            Open(_menu.Room.Containers.First(item => !item.IsLocked));
            Assert.AreEqual("Mind the door.", notes.Text);
            Assert.AreEqual(3, gear.Reserve);
            Assert.AreEqual(0, gear.Packed);
            notes.PutAway();
            Assert.IsFalse(notes.IsOpen);
            Assert.Throws<InvalidOperationException>(() => house.WithHidden(interior, HiddenFind.OfNote(false, 0, 9, "Nowhere.")));
        }

        private HouseSearch HouseWithThreeRooms(out Dictionary<int, InteriorRoom> rooms)
        {
            return HouseWithThreeRooms(out rooms, out _);
        }

        // Three rooms side by side, the middle one with doors to both; its far drawer is the one at the top.
        private HouseSearch HouseWithThreeRooms(out Dictionary<int, InteriorRoom> rooms, out WalkableInterior interior)
        {
            var kind = new RoomKind("Hall", "Hall");
            var areas = new[] { 0, 16, 32 }.Select(x => new GridRect(new GridPosition(x, 0), 16, 16)).ToList();
            var footprint = new GridRect(new GridPosition(0, 0), 48, 16);
            List<LayoutRoom> laid = areas.Select(area => new LayoutRoom(area, kind)).ToList();
            var ground = new FloorLayout(0, footprint, laid)
                .WithWalls(new[]
                {
                    new WallPiece(new WallLine(new GridPosition(16, 2), 3, WallAxis.AlongY), WallPieceKind.Door),
                    new WallPiece(new WallLine(new GridPosition(32, 2), 3, WallAxis.AlongY), WallPieceKind.Door)
                })
                .WithFurniture(new[]
                {
                    new FurniturePiece(new GridRect(new GridPosition(4, 14), 2, 1), FurnitureHeight.Low),
                    new FurniturePiece(new GridRect(new GridPosition(18, 0), 2, 1), FurnitureHeight.Low),
                    new FurniturePiece(new GridRect(new GridPosition(20, 14), 2, 1), FurnitureHeight.Low),
                    new FurniturePiece(new GridRect(new GridPosition(26, 15), 2, 1), FurnitureHeight.Tall),
                    new FurniturePiece(new GridRect(new GridPosition(40, 15), 2, 1), FurnitureHeight.Tall)
                });
            var door = new WallPiece(new WallLine(new GridPosition(0, 0), 2, WallAxis.AlongX), WallPieceKind.Door);
            interior = new WalkableInterior(new InteriorLayout(new[] { ground }, door, laid[0]), InteriorTestKit.Settings().FloorNames);
            rooms = interior.Building.Floors[0].Rooms.Select((room, index) => (room, index)).ToDictionary(pair => pair.index + 1, pair => pair.room);
            return new HouseSearch(new CaptureSettings(), new FakeRandomSource(0.5f))
                .Stock(interior, new StartHouseSettings().WithRifleChance(0f), Point);
        }

        [Test]
        public void EachOpeningReportsHowItCameOpen()
        {
            var openings = new List<OpeningKind>();
            _house.ContainerOpened += (item, opening) => openings.Add(opening);
            Open(_drawer);
            Open(_cupboard);
            CollectionAssert.AreEqual(new[] { OpeningKind.Drawer, OpeningKind.KeyUnlock }, openings);
        }

        [Test]
        public void ForcingALockIsReportedAsForced()
        {
            HandAction gesture = HandAction.None;
            _combat.HandsUsed += (action, point) => gesture = action;
            var openings = new List<OpeningKind>();
            _house.ContainerOpened += (item, opening) => openings.Add(opening);
            Open(_cupboard);
            CollectionAssert.AreEqual(new[] { OpeningKind.Forced }, openings);
            Assert.AreEqual(HandAction.Force, gesture);
        }

        [Test]
        public void ForcingFirstMakesMoreNoiseAndLeavesCashButNoUselessKey()
        {
            Open(_cupboard);
            Assert.IsTrue(_combat.IsArmed);
            Assert.AreEqual(0, _wallet.Balance);
            Open(_drawer);
            Assert.IsFalse(_drawer.FoundKey);
            Assert.AreEqual(10, _wallet.Balance);
            CollectionAssert.AreEqual(new[] { 12f, 2f }, _sounds);
        }

        [Test]
        public void NoLootThroughFogAcrossFloorsOrOutside()
        {
            _menu.WithSight(point => false);
            Open(_drawer);
            _menu.WithSight(point => true);
            _occupied = _interior.Building.Floors[1].Rooms[0];
            Open(_drawer);
            _occupied = null;
            Open(_drawer);
            Assert.IsFalse(_drawer.IsOpen);
            Assert.IsEmpty(_sounds);
        }

        [Test]
        public void InASquadTheSoldierInTheRoomSearches()
        {
            _selection.Replace(new[] { new FakeSelectable(Vector3.Zero), _unit });
            Open(_drawer);
            Assert.IsTrue(_drawer.IsOpen);
        }

        [Test]
        public void UnfurnishedRoomHasOnePackAndPreservesRoomLootAndFloorProgress()
        {
            _occupied = _interior.Building.Floors[1].Rooms[0];
            SearchContainer pack = _menu.Room.Containers.Single();
            Assert.IsTrue(pack.IsPack);
            Open(pack);
            Open(pack);
            Assert.AreEqual(20, _wallet.Balance);
            Assert.IsTrue(_combat.IsArmed, "Every room holds a rifle in this fixture.");
            Assert.AreEqual(1, _house.SearchedOn(_menu.Room.Floor));
            _occupied = _interior.StartingRoom;
            Assert.AreEqual(0, _house.SearchedOn(_menu.Room.Floor));
        }

        [Test]
        public void GeneratedApproachesAreInReachOnTheCorrectFloor()
        {
            var settings = new StartHouseSettings();
            var placement = new ContainerPlacement(settings, Point);
            var planner = new InteriorLayoutPlanner(settings, InteriorTestKit.Settings());
            for (int seed = 0; seed < 10; seed++)
            {
                InteriorLayout layout = planner.Plan(seed);
                foreach (FloorLayout floor in layout.Floors)
                {
                    for (int i = 0; i < floor.Rooms.Count; i++)
                    {
                        var items = placement.InRoom(floor, i);
                        Assert.IsNotEmpty(items);
                        foreach (SearchContainer item in items)
                        {
                            Assert.IsTrue(item.InReach(item.Approach), $"Seed {seed}, floor {floor.Index}, {item.Centre} from {item.Approach}");
                            var cell = new GridPosition((int)(item.Approach.X * 2), (int)(item.Approach.Z * 2));
                            Assert.AreSame(floor.Rooms[i], floor.RoomAt(cell));
                            Assert.IsFalse(floor.IsBlocked(cell));
                        }
                    }
                }
            }
        }

        [Test]
        public void FirstHouseOffersBothRoutesAndDoesNotRequireRevealingOtherRooms()
        {
            var settings = new StartHouseSettings().WithRifleChance(1f);
            var interiors = InteriorTestKit.Settings();
            var units = new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } };
            // The start room is the small hall by the front door, so not every seed leaves space for a cupboard and a chest.
            bool offersBoth = false;
            for (int seed = 0; seed < SeedsTried && !offersBoth; seed++)
            {
                var layout = new InteriorLayoutPlanner(settings, interiors).Plan(seed);
                var interior = new WalkableInterior(layout, interiors.FloorNames);
                var house = new HouseSearch(new CaptureSettings(), new FakeRandomSource(0.5f))
                    .Stock(interior, settings, Point)
                    .Watch(units, unit => interior.StartingRoom, _wallet);
                var room = house.CurrentRoom(_unit);
                offersBoth = room.Containers.Any(item => item.IsLocked) && room.Containers.Any(item => !item.IsCupboard);
            }

            Assert.IsTrue(offersBoth);
        }

        [Test]
        public void LastUnarmedSearcherCanRecoverAfterAnArmedTeammateLootsTheStash()
        {
            _combat.Arm();
            Open(_cupboard);
            Open(_drawer);
            _combat.Disarm();
            _occupied = _interior.Building.Floors[1].Rooms[0];
            Open(_menu.Room.Containers.Single());
            Assert.IsTrue(_combat.IsArmed);
            Assert.AreEqual(_house.RoomCount, _house.RoomsSearched);
        }

        [Test]
        public void OverflowCanBeCollectedLaterWithoutRepeatingCashNoiseOrOpening()
        {
            var gear = new SurvivorGear(new GearSettings().WithEquipment(1, 3, 10));
            _combat.Carry(gear);
            _house.WithSupplies();
            int openings = 0;
            _house.ContainerOpened += (item, kind) => openings++;
            gear.TryPack(PackItem.Bottle);
            Open(_drawer);
            Assert.IsTrue(gear.HasKnife);
            Assert.IsFalse(_drawer.IsEmpty);
            Assert.IsTrue(gear.TryThrowBottle());
            Open(_drawer);
            Assert.IsTrue(_drawer.IsEmpty);
            Assert.AreEqual(1, gear.Bottles);
            Assert.AreEqual(10, _wallet.Balance);
            Assert.AreEqual(1, _sounds.Count);
            Assert.AreEqual(1, openings);
            Open(_cupboard);
            _occupied = _interior.Building.Floors[1].Rooms[0];
            Open(_menu.Room.Containers.Single());
            Assert.IsFalse(gear.HasPistol);
            Assert.AreEqual(0, gear.Reserve);
        }

        [Test]
        public void TakingTheKnifeOpensItsNoticeOnce()
        {
            _combat.Carry(new SurvivorGear(new GearSettings()));
            _house.WithSupplies();
            var notice = ImportantFindNotice.OfKnife(_house);
            var changes = new List<bool>();
            notice.OpenChanged += changes.Add;

            Open(_cupboard);
            Assert.IsFalse(notice.IsOpen);

            Open(_drawer);
            Assert.IsTrue(notice.IsOpen);

            notice.Dismiss();
            notice.Dismiss();
            Open(_drawer);
            Assert.IsFalse(notice.IsOpen);
            CollectionAssert.AreEqual(new[] { true, false }, changes);
        }

        [Test]
        public void TakingTheMedicineOpensItsNoticeAlsoWithAFullPack()
        {
            var gear = new SurvivorGear(new GearSettings());
            while (gear.TryPack(PackItem.Bottle))
            {
            }

            _combat.Carry(gear);
            RoomSearch room = _house.CurrentRoom(_unit);
            _house.WithMedicineOn(room, _drawer);
            ImportantFindNotice notice = ImportantFindNotice.OfMedicine(_house);

            Open(_drawer);
            Assert.IsFalse(notice.IsOpen, "It lies on the drawer, not in it.");

            Open(room.Containers.Single(item => item.Supplies.Medicine));
            Assert.IsTrue(notice.IsOpen);
        }

        [Test]
        public void AKnifeLeftBehindOpensTheNoticeWhenItIsTakenLater()
        {
            _house.WithSupplies();
            var notice = ImportantFindNotice.OfKnife(_house);
            Open(_drawer);
            Assert.IsFalse(notice.IsOpen, "A soldier without gear takes nothing.");

            _combat.Carry(new SurvivorGear(new GearSettings()));
            Open(_drawer);
            Assert.IsTrue(notice.IsOpen);
        }

        [Test]
        public void FindsAndTheKnifeNoticeWaitForTheDrawerToOpen()
        {
            _combat.Carry(new SurvivorGear(new GearSettings()));
            _house.WithSupplies().RevealingAfter(new OpeningTiming(new StartHouseSettings()));
            var notice = ImportantFindNotice.OfKnife(_house);
            var reports = 0;
            _house.ItemsFound += _ => reports++;
            float openSeconds = new OpeningTiming(new StartHouseSettings()).RevealSeconds(OpeningKind.Drawer);

            Open(_drawer);
            _house.Tick(openSeconds / 2f);
            Assert.IsFalse(notice.IsOpen);
            Assert.AreEqual(0, reports);

            _house.Tick(openSeconds);
            Assert.IsTrue(notice.IsOpen);
            Assert.AreEqual(1, reports);
        }

        [Test]
        public void WithNoRifleChanceNoContainerHoldsARifle()
        {
            var settings = new StartHouseSettings();
            var interiors = InteriorTestKit.Settings();
            var layout = new InteriorLayoutPlanner(settings, interiors).Plan(0);
            var interior = new WalkableInterior(layout, interiors.FloorNames);
            var units = new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } };
            var house = new HouseSearch(new CaptureSettings(), new FakeRandomSource(0f))
                .Stock(interior, settings, Point)
                .WithSupplies()
                .Watch(units, unit => interior.StartingRoom, _wallet);

            Assert.AreEqual(0f, settings.RifleChancePerRoom);
            Assert.IsFalse(house.Rooms.SelectMany(room => room.Containers).Any(item => item.IsLocked), "Only a rifle cupboard is ever locked.");
        }

        [Test]
        public void AWoodPileHoldsLoosePlanksThatTheSoldierTakesWhileThePackHasRoom()
        {
            var gear = new SurvivorGear(new GearSettings().WithEquipment(1, 3, 10));
            _combat.Carry(gear);
            _house.WithWoodPile(1, 0, 4);
            SearchContainer pile = _house.Rooms.SelectMany(room => room.Containers).Single(item => item.IsWoodPile);
            Assert.IsTrue(pile.IsPack);
            _occupied = _interior.Building.Floors[1].Rooms[0];

            Open(pile);

            Assert.AreEqual(gear.Settings.PackSlots, gear.Planks);
            Assert.AreEqual(gear.Settings.PackSlots, pile.Supplies.TookPlanks);
            Assert.AreEqual(4 - gear.Settings.PackSlots, pile.Supplies.Planks);
            Assert.IsFalse(pile.IsEmpty, "A full pack leaves planks behind.");
            StringAssert.Contains("Pack full", _menu.ButtonText(pile));
            StringAssert.Contains("planks", _menu.ButtonText(pile));
            Assert.Throws<ArgumentOutOfRangeException>(() => _house.WithWoodPile(1, 0, 0));
        }

        [Test]
        public void NoiseAndRifleSettingsRejectInvalidValues()
        {
            Assert.Throws<ArgumentException>(() => new StartHouseSettings().WithSearchNoise(5, 5, 12));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithSearchNoise(0, 5, 12));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRifleChance(1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRifleChance(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRifleChance(float.NaN));
        }

        [TestCase(0f)]
        [TestCase(1f)]
        public void PlanksReplaceBottlesOutsideTheStartRoomAndAlwaysMakeOneBarricade(float chancePerChest)
        {
            var area = new GridRect(new GridPosition(0, 0), 16, 16);
            var hall = new LayoutRoom(area, new RoomKind("Hall", "Hall"));
            var bedroom = new LayoutRoom(area, new RoomKind("Bedroom", "Bedroom"));
            var ground = new FloorLayout(0, area, new[] { hall }).WithFurniture(new[]
            {
                new FurniturePiece(new GridRect(area.Min, 2, 2), FurnitureHeight.Low),
                new FurniturePiece(new GridRect(new GridPosition(6, 0), 2, 2), FurnitureHeight.Low)
            });
            var upper = new FloorLayout(1, area, new[] { bedroom }).WithFurniture(new[]
            {
                new FurniturePiece(new GridRect(area.Min, 2, 2), FurnitureHeight.Low),
                new FurniturePiece(new GridRect(new GridPosition(6, 0), 2, 2), FurnitureHeight.Low),
                new FurniturePiece(new GridRect(new GridPosition(12, 0), 2, 2), FurnitureHeight.Low),
                new FurniturePiece(new GridRect(new GridPosition(0, 12), 2, 2), FurnitureHeight.Low)
            });
            var door = new WallPiece(new WallLine(area.Min, 2, WallAxis.AlongX), WallPieceKind.Door);
            var interior = new WalkableInterior(new InteriorLayout(new[] { ground, upper }, door, hall), InteriorTestKit.Settings().FloorNames);
            HouseSearch house = new HouseSearch(new CaptureSettings(), new FakeRandomSource(0.5f))
                .Stock(interior, new StartHouseSettings().WithRifleChance(0f), Point)
                .WithSupplies();
            List<SearchContainer> elsewhere = house.Rooms.Where(room => room.Room != interior.StartingRoom).SelectMany(room => room.Containers).ToList();
            int bottles = elsewhere.Count(item => item.Supplies.Pocket == PackItem.Bottle);
            Assert.GreaterOrEqual(bottles, 3, "The test needs more chests than one barricade takes.");

            var doors = new DoorSettings().WithBarricading(2, 1f, 1f).WithPlankChance(chancePerChest);
            house.WithPlanks(doors);
            int planks = elsewhere.Count(item => item.Supplies.Pocket == PackItem.Plank);
            Assert.AreEqual(chancePerChest > 0f ? bottles : 2, planks);
            Assert.IsFalse(house.Rooms.Where(room => room.Room == interior.StartingRoom).SelectMany(room => room.Containers)
                .Any(item => item.Supplies.Pocket == PackItem.Plank));
        }
    }
}
