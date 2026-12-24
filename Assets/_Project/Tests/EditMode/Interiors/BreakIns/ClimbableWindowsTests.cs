using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    public sealed class ClimbableWindowsTests
    {
        private static readonly GridRect Area = new GridRect(new GridPosition(0, 0), 8, 6);

        [TestCase(0, 6, WallAxis.AlongX, Facing.North, 1, 4)]
        [TestCase(0, 0, WallAxis.AlongX, Facing.South, 1, 1)]
        [TestCase(8, 1, WallAxis.AlongY, Facing.East, 6, 2)]
        [TestCase(0, 1, WallAxis.AlongY, Facing.West, 1, 2)]
        public void FurnitureBehindTheMiddleOfAWindow_BlocksIt(int x, int y, WallAxis axis, Facing outward, int furnitureX, int furnitureY)
        {
            WallPiece window = Window(x, y, axis).Exterior(outward);
            Assert.AreEqual(1, ClimbableWindows.In(Floor(window)).Count);

            var chest = new FurniturePiece(new GridRect(new GridPosition(furnitureX, furnitureY), 1, 1), FurnitureHeight.Low);
            Assert.IsEmpty(ClimbableWindows.In(Floor(window).WithFurniture(new[] { chest })));
        }

        [Test]
        public void OnlyWindowsInOutsideWallsCount()
        {
            Assert.IsEmpty(ClimbableWindows.In(Floor(Window(3, 1, WallAxis.AlongY))));
        }

        private static WallPiece Window(int x, int y, WallAxis axis)
        {
            return new WallPiece(new WallLine(new GridPosition(x, y), 3, axis), WallPieceKind.Window);
        }

        private static FloorLayout Floor(WallPiece window)
        {
            var room = new LayoutRoom(Area, new RoomKind("Room", "Room"));
            return new FloorLayout(0, Area, new[] { room }).WithWalls(new[] { window });
        }
    }
}
