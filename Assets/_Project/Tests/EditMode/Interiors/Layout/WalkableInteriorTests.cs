using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class WalkableInteriorTests
    {
        private InteriorLayout _layout;
        private WalkableInterior _interior;

        [SetUp]
        public void SetUp()
        {
            InteriorSettings interiors = InteriorTestKit.Settings();
            _layout = new InteriorLayoutPlanner(new StartHouseSettings(), interiors).Plan(7);
            _interior = new WalkableInterior(_layout, interiors.FloorNames);
        }

        [Test]
        public void EveryWalkableCellMapsToItsOwnRoomEvenWhenNamesRepeat()
        {
            foreach (FloorLayout floor in _layout.Floors)
            {
                InteriorFloor mapped = _interior.Building.Floors[floor.Index];
                Assert.AreEqual(floor.Rooms.Count, mapped.Rooms.Count);
                for (int index = 0; index < floor.Rooms.Count; index++)
                {
                    LayoutRoom room = floor.Rooms[index];
                    Assert.AreSame(room.Kind, mapped.Rooms[index].Kind);
                    foreach (GridPosition cell in room.Area.Cells().Where(cell => !floor.IsBlocked(cell)))
                    {
                        Assert.AreSame(mapped.Rooms[index], _interior.RoomAt(floor.Index, cell));
                    }
                }
            }

            Assert.AreEqual(FloorKind.Ground, _interior.Building.Floors[0].Kind);
            Assert.AreEqual(FloorKind.Upper, _interior.Building.Floors[1].Kind);
        }

        [Test]
        public void OutsideAndOnTheStairsThereIsNoSearchableRoom()
        {
            GridPosition stairs = _layout.Ground.StairsUp.Area.Min;
            Assert.IsNull(_interior.RoomAt(0, stairs));
            Assert.IsNull(_interior.RoomAt(1, stairs));
            Assert.IsNull(_interior.RoomAt(0, new GridPosition(-1, 0)));
            Assert.IsNull(_interior.RoomAt(_layout.Floors.Count, _layout.StartCells().First()));
        }
    }
}
