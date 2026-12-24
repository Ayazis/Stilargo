using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Scenarios;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class FlashlightPlacementTests
    {
        private static readonly GridPosition Soldier = new GridPosition(0, 0);

        [Test]
        public void ItLiesAFewStepsFromTheSoldier()
        {
            GridPosition cell = Corridor(20).CellsFor(Soldier).First();

            Assert.AreEqual(4, cell.X);
        }

        [Test]
        public void InATinyRoom_ItLiesAsFarAwayAsItCan()
        {
            Assert.AreEqual(2, Corridor(3).CellsFor(Soldier).First().X);
        }

        [Test]
        public void ItShinesDownTheLongestStretchOfFloor()
        {
            Assert.AreEqual(19, Corridor(20).AimFrom(new GridPosition(4, 0)).X);
            Assert.AreEqual(0, Corridor(20).AimFrom(new GridPosition(15, 0)).X);
        }

        [Test]
        public void ARoomWithoutFreeFloor_Throws()
        {
            Assert.Throws<ArgumentException>(() => new FlashlightPlacement(Enumerable.Empty<GridPosition>(), 0.5f));
        }

        private static FlashlightPlacement Corridor(int cells)
        {
            return new FlashlightPlacement(Enumerable.Range(0, cells).Select(x => new GridPosition(x, 0)), 0.5f);
        }
    }
}
