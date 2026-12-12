using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class LayoutPartsTests
    {
        [Test]
        public void WallLine_AlongX_SeparatesTheRowsEitherSide()
        {
            var line = new WallLine(new GridPosition(2, 5), 3, WallAxis.AlongX);

            Assert.IsTrue(line.Separates(new GridPosition(3, 4), new GridPosition(3, 5)));
            Assert.IsTrue(line.Separates(new GridPosition(4, 5), new GridPosition(4, 4)));
            Assert.IsFalse(line.Separates(new GridPosition(5, 4), new GridPosition(5, 5)), "Past the line's end.");
            Assert.IsFalse(line.Separates(new GridPosition(3, 5), new GridPosition(4, 5)), "A step along the line.");
        }

        [Test]
        public void WallLine_InnerOffsetOf_OnlyCountsCornersStrictlyInside()
        {
            var line = new WallLine(new GridPosition(0, 0), 10, WallAxis.AlongY);

            Assert.AreEqual(4, line.InnerOffsetOf(new GridPosition(0, 4)));
            Assert.AreEqual(-1, line.InnerOffsetOf(new GridPosition(0, 0)));
            Assert.AreEqual(-1, line.InnerOffsetOf(new GridPosition(0, 10)));
            Assert.AreEqual(-1, line.InnerOffsetOf(new GridPosition(1, 4)));
        }

        [Test]
        public void WallCutter_SplitsALineIntoSolidAndOpenings()
        {
            var line = new WallLine(new GridPosition(0, 0), 10, WallAxis.AlongX);

            List<WallPiece> pieces = WallCutter.Cut(line, new[] { new WallOpening(3, 2, WallPieceKind.Door) });

            CollectionAssert.AreEqual(new[] { WallPieceKind.Solid, WallPieceKind.Door, WallPieceKind.Solid }, pieces.Select(piece => piece.Kind));
            Assert.AreEqual(10, pieces.Sum(piece => piece.Line.Length));
            Assert.AreEqual(new GridPosition(3, 0), pieces[1].Line.Start);
        }

        [Test]
        public void WallCutter_OverlappingOpenings_Fail()
        {
            var line = new WallLine(new GridPosition(0, 0), 10, WallAxis.AlongX);

            Assert.Throws<ArgumentException>(() => WallCutter.Cut(line, new[] { new WallOpening(2, 3, WallPieceKind.Door), new WallOpening(4, 2, WallPieceKind.Window) }));
        }

        [Test]
        public void WallPiece_DoorsLetPeopleThrough_WindowsLetSightThrough()
        {
            var line = new WallLine(new GridPosition(0, 0), 2, WallAxis.AlongX);

            Assert.IsFalse(new WallPiece(line, WallPieceKind.Door).BlocksMovement);
            Assert.IsTrue(new WallPiece(line, WallPieceKind.Window).BlocksMovement);
            Assert.IsFalse(new WallPiece(line, WallPieceKind.Window).BlocksSight);
            Assert.IsTrue(new WallPiece(line, WallPieceKind.Solid).BlocksSight);
        }

        [Test]
        public void RoomSplitter_TilesTheFloor_AndNeverCutsThroughTheProtectedArea()
        {
            var footprint = new GridRect(new GridPosition(0, 0), 40, 30);
            var guarded = new GridRect(new GridPosition(0, 26), 12, 4);
            for (int seed = 0; seed < 20; seed++)
            {
                RoomSplit split = new RoomSplitter(10, 20, new Random(seed)).Split(footprint, guarded);

                Assert.AreEqual(40 * 30, split.Rooms.Sum(room => room.Width * room.Height));
                Assert.AreEqual(1, split.Rooms.Count(room => room.Overlaps(guarded)), "The protected area must stay in one room.");
                Assert.AreEqual(split.Rooms.Count - 1, split.Walls.Count, "Each cut adds one room.");
            }
        }

        [Test]
        public void FloorLayout_WallsAndFurnitureBlockSteps_DoorsDoNot()
        {
            var footprint = new GridRect(new GridPosition(0, 0), 4, 2);
            var room = new LayoutRoom(footprint, new Stilargo.Core.Interiors.RoomKind("Room", "Room"));
            var wall = new WallLine(new GridPosition(2, 0), 2, WallAxis.AlongY);
            var floor = new FloorLayout(0, footprint, new[] { room })
                .WithWalls(WallCutter.Cut(wall, new[] { new WallOpening(1, 1, WallPieceKind.Door) }))
                .WithFurniture(new[] { new FurniturePiece(new GridRect(new GridPosition(3, 0), 1, 1), FurnitureHeight.Low) });

            Assert.IsFalse(floor.CanStep(new GridPosition(1, 0), new GridPosition(2, 0)), "Solid wall.");
            Assert.IsTrue(floor.CanStep(new GridPosition(1, 1), new GridPosition(2, 1)), "Doorway.");
            Assert.IsFalse(floor.CanStep(new GridPosition(2, 0), new GridPosition(3, 0)), "Furniture.");
            Assert.IsFalse(floor.CanStep(new GridPosition(3, 1), new GridPosition(4, 1)), "Outside the house.");
        }

        [Test]
        public void SlabParts_CoverEverythingButTheHole()
        {
            var slab = new GridRect(new GridPosition(0, 0), 20, 10);
            var hole = new GridRect(new GridPosition(3, 6), 8, 4);

            List<GridRect> parts = SlabParts.Around(slab, hole);

            Assert.AreEqual((20 * 10) - (8 * 4), parts.Sum(part => part.Width * part.Height));
            Assert.IsFalse(parts.Any(part => part.Overlaps(hole)));
            Assert.IsFalse(parts.Any(part => parts.Any(other => !ReferenceEquals(part, other) && !part.Equals(other) && part.Overlaps(other))));
        }

        [Test]
        public void SlabParts_WithoutAHoleInside_IsTheWholeSlab()
        {
            var slab = new GridRect(new GridPosition(0, 0), 5, 5);

            CollectionAssert.AreEqual(new[] { slab }, SlabParts.Around(slab, new GridRect(new GridPosition(10, 10), 2, 2)));
        }
    }
}
