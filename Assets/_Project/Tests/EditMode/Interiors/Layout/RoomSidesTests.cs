using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class RoomSidesTests
    {
        private static readonly RoomKind Kind = new RoomKind("Hall", "Hall");

        // Two rooms side by side in the south, one across the whole north.
        private readonly LayoutRoom _southWest = new LayoutRoom(new GridRect(new GridPosition(0, 0), 4, 5), Kind);
        private readonly LayoutRoom _southEast = new LayoutRoom(new GridRect(new GridPosition(4, 0), 6, 5), Kind);
        private readonly LayoutRoom _north = new LayoutRoom(new GridRect(new GridPosition(0, 5), 10, 5), Kind);

        private FloorLayout Floor()
        {
            return new FloorLayout(0, new GridRect(new GridPosition(0, 0), 10, 10), new[] { _southWest, _southEast, _north });
        }

        [Test]
        public void Of_WallCrossingAJunction_SplitsWhereTheRoomChanges()
        {
            var wall = new WallPiece(new WallLine(new GridPosition(0, 5), 10, WallAxis.AlongX), WallPieceKind.Solid);

            IReadOnlyList<WallRun> runs = RoomSides.Of(Floor(), wall);

            CollectionAssert.AreEqual(new[] { 4, 6 }, runs.Select(run => run.Line.Length));
            CollectionAssert.AreEqual(new[] { _southWest, _southEast }, runs.Select(run => run.Before));
            Assert.IsTrue(runs.All(run => run.Beyond == _north));
        }

        [Test]
        public void Of_InnerWallAlongY_KnowsWestAndEast()
        {
            var wall = new WallPiece(new WallLine(new GridPosition(4, 0), 5, WallAxis.AlongY), WallPieceKind.Solid);

            WallRun run = RoomSides.Of(Floor(), wall).Single();

            Assert.AreSame(_southWest, run.Before);
            Assert.AreSame(_southEast, run.Beyond);
        }

        [Test]
        public void Of_OuterWall_HasNoRoomOutside()
        {
            var wall = new WallPiece(new WallLine(new GridPosition(0, 0), 4, WallAxis.AlongX), WallPieceKind.Solid).Exterior(Facing.South);

            WallRun run = RoomSides.Of(Floor(), wall).Single();

            Assert.IsNull(run.Before);
            Assert.AreSame(_southWest, run.Beyond);
        }
    }
}
