using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class FurnitureFacingTests
    {
        private static readonly GridRect Room = new GridRect(new GridPosition(0, 0), 10, 10);

        [TestCase(2, 0, 3, 1, Facing.North)]
        [TestCase(2, 9, 3, 1, Facing.South)]
        [TestCase(0, 2, 1, 3, Facing.East)]
        [TestCase(9, 2, 1, 3, Facing.West)]
        public void FrontLooksAwayFromTheWallAlongTheLongSide(int x, int y, int width, int height, Facing expected)
        {
            var area = new GridRect(new GridPosition(x, y), width, height);

            Assert.AreEqual(expected, FurnitureFacing.Of(area, Room, new GridPosition(5, 5)));
        }

        [Test]
        public void ASquarePieceFacesWhereItIsApproachedFrom()
        {
            var area = new GridRect(new GridPosition(0, 0), 2, 2);

            Assert.AreEqual(Facing.East, FurnitureFacing.Of(area, Room, new GridPosition(4, 1)));
            Assert.AreEqual(Facing.North, FurnitureFacing.Of(area, Room, new GridPosition(1, 4)));
        }

        [Test]
        public void DefaultFurnitureIsOneCellDeep()
        {
            var settings = new StartHouseSettings();

            Assert.AreEqual(1, settings.MaxFurnitureDepthCells);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => settings.WithFurnitureDepth(2, 1));
        }
    }
}
