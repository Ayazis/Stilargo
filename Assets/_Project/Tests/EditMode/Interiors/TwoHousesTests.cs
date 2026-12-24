using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Sound;
using Stilargo.Tests.EditMode.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors
{
    /// <summary>
    /// The start house (<see cref="DoorTestKit"/>, two storeys here) at (0, 0) and a walled one-storey house of 6 x 6 m with
    /// its corner at (20, 0). The second has a front door in its south wall at x 22–23.
    /// </summary>
    public sealed class TwoHousesTests
    {
        private const float StoreyMetres = 3.5f;
        private const float SecondHouseEast = 20f;

        private static readonly WorldPoint InStartHouse = new WorldPoint(2.5f, 2.5f);
        private static readonly WorldPoint InSecondHouse = new WorldPoint(22.5f, 2.5f);
        private static readonly WorldPoint NorthOfSecondHouse = new WorldPoint(22.5f, 8.5f);
        private static readonly WorldPoint SouthOfSecondHouse = new WorldPoint(22.5f, -1.5f);

        private InteriorLayout _startHouse;
        private InteriorLayout _secondHouse;
        private HouseDoors _doors;
        private VisibilityGrid _grid;

        [SetUp]
        public void BuildBothHouses()
        {
            InteriorLayout ground = DoorTestKit.Layout();
            var attic = new FloorLayout(1, ground.Ground.Footprint, ground.Ground.Rooms);
            _startHouse = new InteriorLayout(new[] { ground.Ground, attic }, ground.Entrance, ground.StartRoom);
            _secondHouse = SecondHouse();
            var sites = new[] { new DoorSite(_startHouse, (doorway, floor) => SpotAt(doorway, 0f)), new DoorSite(_secondHouse, (doorway, floor) => SpotAt(doorway, SecondHouseEast)) };
            _doors = new HouseDoors(sites, new DoorSettings().WithEntranceCloseDelay(5f).WithInsideDoorsStartClosed(1f));
            _grid = new VisibilityGrid(40, 40, 1f);
            _grid.UseInterior(Sight(_startHouse, 0f));
            _grid.UseInterior(Sight(_secondHouse, SecondHouseEast));
        }

        [Test]
        public void Doors_CoverBothHouses_ButOnlyTheStartHouseWaitsWithItsFrontDoorOpen()
        {
            Assert.AreEqual(_doors.All.Count, _doors.Of(_startHouse).Count + _doors.Of(_secondHouse).Count);
            Assert.AreSame(_startHouse.Entrance, _doors.Entrance.Doorway);
            Assert.IsFalse(_doors.Entrance.IsShut);
            Assert.IsTrue(_doors.IsShut(_secondHouse.Entrance));
        }

        [Test]
        public void Doors_ShuttingThoseOfOneHouse_LeavesTheOtherAlone()
        {
            _doors.ShutInsideDoors(_secondHouse, new SystemRandomSource(1));
            Assert.IsFalse(_doors.IsShut(DoorTestKit.InsideDoorway));

            _doors.ShutInsideDoors(_startHouse, new SystemRandomSource(1));
            Assert.IsTrue(_doors.IsShut(DoorTestKit.InsideDoorway));
        }

        [Test]
        public void Doors_NoHouses_Throws()
        {
            Assert.Throws<ArgumentException>(() => new HouseDoors(Array.Empty<DoorSite>(), new DoorSettings()));
        }

        [Test]
        public void Fog_SoldierInTheSecondHouse_SeesThatHouseOnly()
        {
            _grid.Register(new StaticVisionSource(InSecondHouse, 30f));
            _grid.Refresh();

            Assert.IsTrue(_grid.IsVisible(InSecondHouse));
            Assert.IsFalse(_grid.IsVisible(NorthOfSecondHouse), "Behind its wall.");
            Assert.IsFalse(_grid.IsVisible(InStartHouse), "In another house, behind its wall.");
        }

        [Test]
        public void Fog_TheFirstHouseAdded_IsTheStartHouse()
        {
            Assert.AreEqual(2, _grid.Interiors.Count);
            Assert.AreSame(_startHouse, _grid.Interior.Sight.Layout);
            Assert.AreSame(_secondHouse, _grid.Interiors[1].Sight.Layout);
        }

        [Test]
        public void Fog_HouseInBetween_HidesWhatIsInsideTheOther()
        {
            // The start house has no outer walls but its dividing one, so without the second house's west wall this is clear.
            var westOfSecond = new WorldPoint(18.5f, 2.5f);
            _grid.Register(new StaticVisionSource(westOfSecond, 30f));
            _grid.Refresh();

            Assert.IsTrue(_grid.IsVisible(new WorldPoint(12.5f, 2.5f)));
            Assert.IsFalse(_grid.IsVisible(InSecondHouse));
        }

        [Test]
        public void LineOfSight_TheSecondHousesWallsAndShutDoorBlockIt()
        {
            Assert.IsFalse(_grid.HasLineOfSight(NorthOfSecondHouse, SouthOfSecondHouse, 1.7f));
            Assert.IsFalse(_grid.IsClearOfHouses(InSecondHouse, SouthOfSecondHouse));

            _doors.All.Single(door => door.Doorway == _secondHouse.Entrance).TryOpen();

            Assert.IsTrue(_grid.IsClearOfHouses(InSecondHouse, SouthOfSecondHouse));
        }

        [Test]
        public void Sound_WallsOfTheSecondHouseStopIt_AndItsShutDoorMufflesIt()
        {
            var space = new WorldSoundSpace(_grid, 1.6f);

            Assert.AreEqual(SoundBarrier.Solid, space.Between(ToVector(InSecondHouse), ToVector(NorthOfSecondHouse)));
            Assert.AreEqual(SoundBarrier.Muffling, space.Between(ToVector(InSecondHouse), ToVector(SouthOfSecondHouse)));
            Assert.AreEqual(SoundBarrier.None, space.Between(ToVector(InSecondHouse), ToVector(InSecondHouse) + Vector3.UnitX));
        }

        [Test]
        public void Sound_UpperStoreyOfTheStartHouse_HasNoWayToTheSecond()
        {
            var space = new WorldSoundSpace(_grid, 1.6f);
            var upstairs = new Vector3(2.5f, StoreyMetres, 2.5f);

            Assert.AreEqual(2, space.StoreyCount);
            Assert.AreEqual(1, space.StoreyAt(upstairs));
            Assert.AreEqual(0, space.StoreyAt(ToVector(InSecondHouse)));
            Assert.AreEqual(SoundBarrier.Solid, space.Between(upstairs, ToVector(InSecondHouse)));
            Assert.IsFalse(space.IsOpenTo(ToVector(InSecondHouse), 1));
        }

        private InteriorSight Sight(InteriorLayout layout, float east)
        {
            return new InteriorSight(layout, new StartHouseSettings().WithGrid(1f, StoreyMetres), new WorldPoint(east, 0f)).WithDoors(_doors);
        }

        private static InteriorLayout SecondHouse()
        {
            var area = new GridRect(new GridPosition(0, 0), 6, 6);
            var room = new LayoutRoom(area, new RoomKind("Room", "Room"));
            WallPiece frontDoor = Wall(2, 0, 1, WallAxis.AlongX, WallPieceKind.Door).Exterior(Facing.South);
            FloorLayout ground = new FloorLayout(0, area, new[] { room }).WithWalls(new[]
            {
                Wall(0, 0, 2, WallAxis.AlongX, WallPieceKind.Solid).Exterior(Facing.South),
                frontDoor,
                Wall(3, 0, 3, WallAxis.AlongX, WallPieceKind.Solid).Exterior(Facing.South),
                Wall(0, 6, 6, WallAxis.AlongX, WallPieceKind.Solid).Exterior(Facing.North),
                Wall(0, 0, 6, WallAxis.AlongY, WallPieceKind.Solid).Exterior(Facing.West),
                Wall(6, 0, 6, WallAxis.AlongY, WallPieceKind.Solid).Exterior(Facing.East)
            });
            return new InteriorLayout(new[] { ground }, frontDoor, room);
        }

        private static WallPiece Wall(int x, int y, int length, WallAxis axis, WallPieceKind kind)
        {
            return new WallPiece(new WallLine(new GridPosition(x, y), length, axis), kind);
        }

        private static DoorSpot SpotAt(WallPiece doorway, float east)
        {
            return new DoorSpot(new Vector3(east + doorway.Line.Start.X + 0.5f, 0f, doorway.Line.Start.Y), Vector3.UnitZ);
        }

        private static Vector3 ToVector(WorldPoint point)
        {
            return new Vector3(point.X, point.Y, point.Z);
        }
    }
}
