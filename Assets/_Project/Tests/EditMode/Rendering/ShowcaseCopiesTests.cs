using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class ShowcaseCopiesTests
    {
        private const int GridSize = 100;
        private const float CellSize = 2f;

        [Test]
        public void None_PicksNoPlots()
        {
            Assert.IsFalse(ShowcaseCopies.None.AreRequested);
            Assert.IsEmpty(ShowcaseCopies.None.PlotsIn(Layout(House(0, 0))));
        }

        [Test]
        public void PlotsIn_TakesTheNearestBuildingsAroundTheChosenOne()
        {
            Plot far = House(80, 0);
            Plot chosen = House(20, 20);
            Plot near = House(30, 20);
            Plot nearer = House(20, 26);

            IReadOnlyList<Plot> plots = new ShowcaseCopies(3, 1).PlotsIn(Layout(far, chosen, near, nearer));

            CollectionAssert.AreEqual(new[] { chosen, nearer, near }, plots);
        }

        [Test]
        public void PlotsIn_CountsOnlyPlotsWithABuilding()
        {
            Plot park = new Plot(new GridRect(new GridPosition(22, 20), 4, 4), 1, PlotUse.Park);
            Plot chosen = House(20, 20);
            Plot other = House(60, 60);

            IReadOnlyList<Plot> plots = new ShowcaseCopies(2, 0).PlotsIn(Layout(park, chosen, other));

            CollectionAssert.AreEqual(new[] { chosen, other }, plots);
        }

        [Test]
        public void PlotsIn_MoreCopiesThanBuildings_TakesThemAll()
        {
            Assert.AreEqual(2, new ShowcaseCopies(16, 0).PlotsIn(Layout(House(0, 0), House(40, 0))).Count);
        }

        [Test]
        public void PlotsIn_BuildingIndexPastTheTown_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new ShowcaseCopies(4, 5).PlotsIn(Layout(House(0, 0))));
        }

        [Test]
        public void New_NoCopiesOrNegativeBuilding_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShowcaseCopies(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShowcaseCopies(4, -1));
        }

        private static Plot House(int x, int y)
        {
            return new Plot(new GridRect(new GridPosition(x, y), 4, 4), 2);
        }

        private static CityLayout Layout(params Plot[] plots)
        {
            return new CityLayout(new CityGrid(GridSize, GridSize, CellSize), Array.Empty<GridRect>(), plots);
        }
    }
}
