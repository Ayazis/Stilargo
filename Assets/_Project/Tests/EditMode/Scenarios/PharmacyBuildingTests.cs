using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Scenarios;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Scenarios
{
    /// <summary>The shipped pharmacy: its rooms, which later steps count on, and its spot in the shipped town.</summary>
    public sealed class PharmacyBuildingTests
    {
        private const int WorldSeed = 0;
        private const int Hall = 1;
        private const int SideRoom = 2;
        private const int KeyRoom = 3;
        private const int Storeroom = 4;
        private const float QuaySegmentMetres = 8f;
        private const float FarthestMetres = 160f;

        private PharmacyBuildingSettings _building;
        private StartHouseConfig _startHouseConfig;
        private StartHouseSettings _startHouse;
        private StartHouseSettings _settings;
        private StartHouseLook _look;
        private InteriorSettings _interiors;
        private InteriorLayout _layout;

        [OneTimeSetUp]
        public void PlanTheShippedPharmacy()
        {
            _building = PharmacyConfig.Load().Building;
            _startHouseConfig = StartHouseConfig.Load();
            _startHouse = _startHouseConfig.ToSettings();
            _settings = _building.BasedOn(_startHouse);
            _look = _startHouseConfig.ToLook(_startHouse);
            _interiors = InteriorsConfig.Load().ToSettings();
            _layout = new InteriorLayoutPlanner(_settings, _interiors).Plan(_building.Seed);
        }

        [Test]
        public void ShippedFile_MatchesTheDefaults()
        {
            var defaults = new PharmacyBuildingSettings();

            Assert.AreEqual(defaults.Seed, _building.Seed);
            Assert.AreEqual((defaults.WidthCells, defaults.DepthCells, defaults.Storeys), (_building.WidthCells, _building.DepthCells, _building.Storeys));
            Assert.AreEqual((defaults.MinRoomCells, defaults.MaxRoomCells), (_building.MinRoomCells, _building.MaxRoomCells));
            Assert.AreEqual(defaults.MinDistanceMetres, _building.MinDistanceMetres);
            Assert.AreEqual(defaults.TemplateKey, _building.TemplateKey);
            Assert.AreEqual(defaults.Stock.Bandages, _building.Stock.Bandages);
            Assert.AreEqual(defaults.Stock.Bottles, _building.Stock.Bottles);
            Assert.AreEqual(defaults.Stock.Planks, _building.Stock.Planks);
        }

        [Test]
        public void BasedOn_LeavesTheStartHouseAsItIs_AndSharesItsGrid()
        {
            Assert.AreEqual(2, _startHouse.Storeys);
            Assert.AreEqual(1, _settings.Storeys);
            Assert.AreEqual(_startHouse.CellMetres, _settings.CellMetres);
            Assert.AreEqual(_startHouse.StoreyHeightMetres, _settings.StoreyHeightMetres);
        }

        [Test]
        public void Layout_StoreroomIsADeadEndBehindTheSideRoom()
        {
            PharmacyRooms rooms = Rooms(out _);

            Assert.AreEqual(1, _layout.Floors.Count);
            Assert.IsNull(_layout.Ground.StairsUp);
            Assert.AreEqual(4, rooms.Count);
            Assert.IsTrue(_layout.Entrance.Line.Borders(_layout.Ground.Rooms[Hall - 1].Area));
            Assert.IsNotNull(rooms.DoorBetween(Hall, SideRoom));
            Assert.IsNotNull(rooms.DoorBetween(Hall, KeyRoom));
            Assert.IsNull(rooms.DoorBetween(Hall, Storeroom));
            Assert.IsNull(rooms.DoorBetween(KeyRoom, Storeroom));
            Assert.AreSame(rooms.DoorBetween(SideRoom, Storeroom), rooms.DoorInto(Storeroom));
            Assert.AreEqual("Storeroom", _layout.Ground.Rooms[Storeroom - 1].Kind.Id);
        }

        [Test]
        public void Rooms_AreAskedForByNumber()
        {
            PharmacyRooms rooms = Rooms(out HouseSearch search);

            Assert.AreEqual(Storeroom, rooms.Room(Storeroom).Number);
            Assert.IsTrue(Enumerable.Range(1, rooms.Count).All(number => rooms.Room(number).Containers.Count > 0));
            Assert.AreEqual(_building.Stock.Bandages, search.Rooms.SelectMany(room => room.Containers).Count(item => item.Supplies.Pocket == PackItem.Bandage));
            Assert.Throws<ArgumentOutOfRangeException>(() => rooms.Room(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rooms.Room(rooms.Count + 1));
            Assert.Throws<InvalidOperationException>(() => rooms.DoorInto(Hall), "The hall has two inside doors.");
        }

        [Test]
        public void LockAway_PutsMedicineBehindALockedDoorAndItsKeyInAnotherRoom()
        {
            PharmacyRooms rooms = Rooms(out HouseSearch search);

            rooms.LockAway(search, new StoreroomSettings());

            Assert.IsTrue(rooms.DoorInto(Storeroom).IsLocked);
            Assert.IsTrue(rooms.Room(Storeroom).Containers.Single(item => item.Supplies.Medicine).IsInPlainSight);
            StringAssert.Contains("storeroom", rooms.DoorInto(Storeroom).Name.ToLowerInvariant());
            Assert.AreEqual(1, search.Rooms.SelectMany(room => room.Containers).Count(item => item.Supplies.Medicine));
        }

        [Test]
        public void Dressing_OneStorey_KeepsEveryRoomReachable()
        {
            RoomDressingSettings dressing = RoomDressingConfig.Load();
            IReadOnlyList<DressingPiece> props = new RoomDressingPlanner(dressing, _settings, _look).Plan(_layout, _building.Seed);
            List<FurniturePiece> solids = props.Where(piece => piece.Prop.IsSolid).Select(piece => new FurniturePiece(piece.Area, FurnitureHeight.Low)).ToList();
            FloorLayout dressed = new FloorLayout(0, _layout.Ground.Footprint, _layout.Ground.Rooms)
                .WithWalls(_layout.Ground.Walls)
                .WithFurniture(_layout.Ground.Furniture.Concat(solids).ToList());

            Assert.IsNotEmpty(solids);
            Assert.IsTrue(FloorReach.IsAllReachable(dressed, new GridPosition(_layout.Entrance.Line.Start.X, 0)));
        }

        [Test]
        public void Wear_OneStorey_HasNoCrumbledWallsAndHolesThatFit()
        {
            WallWearSettings wear = StartHouseWearConfig.Load();
            var plan = new WallWearPlan(wear, new RoofOpening(new[] { (0f, 0f), (1f, 0f), (1f, 1f), (0f, 1f) }));
            foreach (WallPiece wall in _layout.Ground.Walls.Where(wall => wall.Kind == WallPieceKind.Solid))
            {
                Assert.AreNotEqual(WallWearKind.Ruined, plan.Of(_layout.Ground, wall, wall.Line.Part(0, 1)).Kind);
                Assert.DoesNotThrow(() => WallHoleShape.In(_layout.Ground, wall, (plan, _settings.CellMetres)).ToList());
            }

            var holes = new FloorHolePlan(_layout, Array.Empty<DressingPiece>(), (1f, _settings.CellMetres));
            Assert.DoesNotThrow(() => holes.Dig(0, new FloorArea((0f, 0f), (6f, 4f))));
        }

        [Test]
        public void Placement_ShippedTown_IsAcrossTheCanalWithinReachOfTheBoat()
        {
            CanalTown town = new CanalTownGenerator(WorldSeed, TownConfig.Load().CanalTown).Generate();
            CityLayout city = new PlotUsePlanner(BuildingsConfig.Load()).Plan(town.Layout, WorldSeed);
            Plot showcase = ShowcaseHouse.Place(city).Replaced;
            StartHouseSite start = PlacementOf(_startHouse, city).Place(city, town.PlayerEntry, new[] { showcase });

            StartHouseSite pharmacy = PlacementOf(_settings, city)
                .AtLeastAway(_building.MinDistanceMetres / city.CellSize)
                .OnlyWhere(area => town.Canal.LiesBetween(area, start.Replaced.Area))
                .Place(city, start.Middle, new[] { showcase, start.Replaced });

            float metres = Vector2.Distance(Middle(start), Middle(pharmacy)) * city.CellSize;
            TestContext.Out.WriteLine($"Start house cells {start.House}, pharmacy cells {pharmacy.House}, {metres:0} m apart.");
            Assert.That(metres, Is.InRange(_building.MinDistanceMetres, FarthestMetres));
            Assert.IsFalse(CanWalk(city, start.Middle, pharmacy.Middle), "Only the boat gets there.");

            float boat = PharmacyConfig.Load().Crossing.LandingCentres(town.Canal, city.CellSize, QuaySegmentMetres).Single() / city.CellSize;
            Assert.IsTrue(CanWalk(city, start.Middle, new GridPosition((int)boat, town.Canal.Water.YMax)));
            Assert.IsTrue(CanWalk(city, new GridPosition((int)boat, town.Canal.Water.Min.Y - 1), pharmacy.Middle));
        }

        // Over streets and open ground only: neither through buildings nor over the canal.
        private static bool CanWalk(CityLayout city, GridPosition from, GridPosition to)
        {
            var closed = new HashSet<GridPosition>(city.Plots.Where(plot => plot.HasBuilding || plot.Use == PlotUse.Water).SelectMany(plot => plot.Area.Cells()));
            var seen = new HashSet<GridPosition> { from };
            var open = new Queue<GridPosition>(seen);
            while (open.Count > 0)
            {
                GridPosition cell = open.Dequeue();
                if (cell == to)
                {
                    return true;
                }

                var neighbours = new[] { new GridPosition(cell.X + 1, cell.Y), new GridPosition(cell.X - 1, cell.Y), new GridPosition(cell.X, cell.Y + 1), new GridPosition(cell.X, cell.Y - 1) };
                foreach (GridPosition next in neighbours.Where(next => city.IsInside(next) && !closed.Contains(next) && seen.Add(next)))
                {
                    open.Enqueue(next);
                }
            }

            return false;
        }

        private StartHousePlacement PlacementOf(StartHouseSettings house, CityLayout city)
        {
            int Cells(float metres) => (int)Math.Ceiling(metres / city.CellSize);
            return new StartHousePlacement(Cells(house.WidthMetres), Cells(house.DepthMetres), Cells(_look.GroundMarginMetres));
        }

        private static Vector2 Middle(StartHouseSite site)
        {
            return new Vector2(site.House.Min.X + (site.House.Width / 2f), site.House.Min.Y + (site.House.Height / 2f));
        }

        private PharmacyRooms Rooms(out HouseSearch search)
        {
            Vector3 PointOf(GridPosition cell, int level) => new Vector3(cell.X, 0f, cell.Y) * _settings.CellMetres;
            var interior = new WalkableInterior(_layout, _interiors.FloorNames);
            search = new HouseSearch(new CaptureSettings(), new SystemRandomSource(1))
                .AlsoStock(interior, _building.Stock, new ContainerPlacement(_settings, PointOf));
            var doors = new HouseDoors(_layout, new DoorSettings(), (doorway, floor) => new DoorSpot(PointOf(doorway.Line.Start, floor), Vector3.UnitX));
            return new PharmacyRooms(_layout, search.GroundRoomsOf(interior), doors);
        }
    }
}
