using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class InteriorLayoutPlannerTests
    {
        private const int SeedsToTry = 25;

        private static InteriorSettings ShippedInteriors()
        {
            return ConfigFile.Read<InteriorsConfig>(InteriorsConfig.FileName).ToSettings();
        }

        private static InteriorLayout Plan(int seed)
        {
            return new InteriorLayoutPlanner(new StartHouseSettings().Validated(), ShippedInteriors()).Plan(seed);
        }

        private static IEnumerable<InteriorLayout> ManyLayouts()
        {
            InteriorSettings interiors = ShippedInteriors();
            var planner = new InteriorLayoutPlanner(new StartHouseSettings().Validated(), interiors);
            return Enumerable.Range(0, SeedsToTry).Select(planner.Plan);
        }

        [Test]
        public void Plan_SameSeed_GivesTheSameHouse()
        {
            InteriorLayout first = Plan(7);
            InteriorLayout second = Plan(7);

            Assert.AreEqual(first.StartRoom.Area, second.StartRoom.Area);
            CollectionAssert.AreEqual(first.Ground.Rooms.Select(room => room.Area), second.Ground.Rooms.Select(room => room.Area));
            CollectionAssert.AreEqual(first.Ground.Furniture.Select(piece => piece.Area), second.Ground.Furniture.Select(piece => piece.Area));
        }

        [Test]
        public void Plan_HasTheConfiguredFloorsAndSize()
        {
            InteriorLayout layout = Plan(1);

            Assert.AreEqual(StartHouseSettings.DefaultStoreys, layout.Floors.Count);
            Assert.AreEqual(StartHouseSettings.DefaultWidthCells, layout.WidthCells);
            Assert.AreEqual(StartHouseSettings.DefaultDepthCells, layout.DepthCells);
        }

        [Test]
        public void Plan_EveryFreeCellOfEveryFloor_CanBeWalkedTo()
        {
            foreach (InteriorLayout layout in ManyLayouts())
            {
                var entrance = new GridPosition(layout.Entrance.Line.Start.X, 0);
                Assert.IsTrue(FloorReach.IsAllReachable(layout.Ground, entrance), "Ground floor not all reachable from the front door.");
                StairFlight stairs = layout.Ground.StairsUp;
                Assert.IsTrue(FloorReach.From(layout.Ground, entrance).ContainsKey(stairs.Foot), "The stairs' foot cannot be reached.");
                Assert.IsTrue(FloorReach.IsAllReachable(layout.Floors[1], stairs.Head), "Upper floor not all reachable from the stairs.");
            }
        }

        [Test]
        public void Plan_RoomsCoverTheWholeFloor_WithinTheRoomSizes()
        {
            foreach (FloorLayout floor in ManyLayouts().SelectMany(layout => layout.Floors))
            {
                Assert.AreEqual(floor.Footprint.Width * floor.Footprint.Height, floor.Rooms.Sum(room => room.Area.Width * room.Area.Height));
                GridRect stairs = (floor.StairsUp ?? floor.StairsDown).Clearance;
                foreach (LayoutRoom room in floor.Rooms)
                {
                    Assert.GreaterOrEqual(System.Math.Min(room.Area.Width, room.Area.Height), StartHouseSettings.DefaultMinRoomCells);

                    // Walls never cut through the stairs, so the room holding them may stay bigger than the maximum.
                    if (!room.Area.Overlaps(stairs))
                    {
                        Assert.LessOrEqual(System.Math.Max(room.Area.Width, room.Area.Height), StartHouseSettings.DefaultMaxRoomCells);
                    }
                }
            }
        }

        [Test]
        public void Plan_FrontDoor_IsADoorInTheSouthWallOfTheGroundFloor()
        {
            InteriorLayout layout = Plan(3);

            Assert.AreEqual(WallPieceKind.Door, layout.Entrance.Kind);
            Assert.IsTrue(layout.Entrance.IsExterior);
            Assert.AreEqual(Facing.South, layout.Entrance.Outward);
            Assert.Contains(layout.Entrance, layout.Ground.Walls.ToList());
        }

        [Test]
        public void Plan_UpperFloors_HaveNoFrontDoor()
        {
            FloorLayout upper = Plan(3).Floors[1];

            Assert.IsFalse(upper.Walls.Any(wall => wall.IsExterior && wall.Kind == WallPieceKind.Door));
        }

        [Test]
        public void Plan_OuterWalls_HaveWindows()
        {
            foreach (FloorLayout floor in Plan(5).Floors)
            {
                foreach (Facing side in new[] { Facing.North, Facing.East, Facing.South, Facing.West })
                {
                    Assert.IsTrue(floor.Walls.Any(wall => wall.IsExterior && wall.Outward == side && wall.Kind == WallPieceKind.Window), $"No window facing {side} on floor {floor.Index}.");
                }
            }
        }

        [Test]
        public void Plan_RoomsAreNamedFromTheTemplate_NearestTheArrivalFirst()
        {
            InteriorLayout layout = Plan(2);

            Assert.AreEqual("Hall", layout.Ground.Rooms[0].Kind.Id);
            Assert.AreEqual("Stairwell", layout.Floors[1].Rooms[0].Kind.Id);
            Assert.IsTrue(layout.Ground.Rooms[0].Area.Contains(new GridPosition(layout.Entrance.Line.Start.X, 0)));
        }

        [Test]
        public void Plan_StartRoom_IsTheHallByTheFrontDoor_WithSpaceToStand()
        {
            foreach (InteriorLayout layout in ManyLayouts())
            {
                Assert.AreSame(layout.Ground.Rooms.First(), layout.StartRoom);
                Assert.IsNotEmpty(layout.StartCells());
                Assert.IsTrue(layout.StartCells().All(cell => layout.StartRoom.Area.Contains(cell) && !layout.Ground.IsBlocked(cell)));
            }
        }

        [Test]
        public void Plan_StartCells_RunNearestTheFrontDoorFirst()
        {
            foreach (InteriorLayout layout in ManyLayouts())
            {
                GridPosition first = layout.StartCells()[0];
                double doorX = layout.Entrance.Line.Start.X + (layout.Entrance.Line.Length / 2.0);

                Assert.LessOrEqual(System.Math.Abs(first.X + 0.5 - doorX), layout.Entrance.Line.Length);
                Assert.LessOrEqual(first.Y, 3, "The first start cell is just inside the front door.");
            }
        }

        [Test]
        public void Plan_Furniture_KeepsOffStairsAndDoorways()
        {
            foreach (InteriorLayout layout in ManyLayouts())
            {
                foreach (FloorLayout floor in layout.Floors)
                {
                    StairFlight stairs = floor.StairsUp ?? floor.StairsDown;
                    foreach (FurniturePiece piece in floor.Furniture)
                    {
                        Assert.IsFalse(piece.Area.Overlaps(stairs.Clearance), "Furniture on the stairs.");
                        foreach (WallPiece door in floor.Walls.Where(wall => wall.Kind == WallPieceKind.Door))
                        {
                            Assert.IsFalse(piece.Area.Overlaps(InteriorLayoutPlanner.DoorFront(door, StartHouseSettings.DefaultPassageCells)), "Furniture in front of a door.");
                        }
                    }
                }
            }
        }

        [Test]
        public void Plan_RoomsGetFurniture()
        {
            Assert.IsTrue(ManyLayouts().All(layout => layout.Floors.All(floor => floor.Furniture.Count > 0)));
        }

        [Test]
        public void Plan_UnknownTemplate_Fails()
        {
            var settings = new StartHouseSettings().WithTemplate("NoSuchTemplate").Validated();

            Assert.Throws<System.ArgumentException>(() => new InteriorLayoutPlanner(settings, ShippedInteriors()).Plan(0));
        }
    }
}
