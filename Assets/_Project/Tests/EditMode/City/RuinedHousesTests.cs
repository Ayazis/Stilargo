using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class RuinedHousesTests
    {
        private const int GridSize = 12;
        private const float CellSize = 2f;
        private const float PlotMetres = 8f;

        private static readonly GridRect House = new GridRect(new GridPosition(4, 4), 4, 4);

        private static CityLayout TownWithStreets(params Facing[] sides)
        {
            var grid = new CityGrid(GridSize, GridSize, CellSize);
            foreach (Facing side in sides)
            {
                for (int along = 4; along < 8; along++)
                {
                    grid.MarkRoad(CellBeside(side, along));
                }
            }

            return new CityLayout(grid, new List<GridRect>(), new List<Plot>());
        }

        private static GridPosition CellBeside(Facing side, int along)
        {
            switch (side)
            {
                case Facing.South:
                    return new GridPosition(along, 3);
                case Facing.North:
                    return new GridPosition(along, 8);
                case Facing.West:
                    return new GridPosition(3, along);
                default:
                    return new GridPosition(8, along);
            }
        }

        private static Plot Corner(Facing front)
        {
            return new Plot(House, 3).Styled(HouseStyle.Corner, front);
        }

        private static RuinKind Ruin(FreeCorner fallenCorner, float depth = PlotMetres)
        {
            return new RuinKind(HouseStyle.Corner, (PlotMetres, depth), fallenCorner);
        }

        [TestCase(Facing.South, Facing.West, FreeCorner.Left)]
        [TestCase(Facing.South, Facing.East, FreeCorner.Right)]
        [TestCase(Facing.North, Facing.East, FreeCorner.Left)]
        [TestCase(Facing.North, Facing.West, FreeCorner.Right)]
        [TestCase(Facing.West, Facing.North, FreeCorner.Left)]
        [TestCase(Facing.East, Facing.North, FreeCorner.Right)]
        public void StreetCorner_IsTheEndOfTheFrontBesideTheSideStreet(Facing front, Facing sideStreet, FreeCorner expected)
        {
            Assert.AreEqual(expected, StreetCorner.Of(Corner(front), TownWithStreets(front, sideStreet)));
        }

        [Test]
        public void StreetCorner_BetweenNeighbours_IsNone()
        {
            Assert.AreEqual(FreeCorner.None, StreetCorner.Of(Corner(Facing.South), TownWithStreets(Facing.South, Facing.North)));
        }

        [Test]
        public void RuinKind_FitsOnlyWhereItsFallenCornerIsFree()
        {
            CityLayout town = TownWithStreets(Facing.South, Facing.West);

            Assert.IsTrue(Ruin(FreeCorner.Left).Fits(Corner(Facing.South), town));
            Assert.IsFalse(Ruin(FreeCorner.Right).Fits(Corner(Facing.South), town));
        }

        [Test]
        public void RuinKind_OfAnotherSizeOrStyle_DoesNotFit()
        {
            CityLayout town = TownWithStreets(Facing.South, Facing.West);

            Assert.IsFalse(Ruin(FreeCorner.Left, depth: 10f).Fits(Corner(Facing.South), town));
            Assert.IsFalse(Ruin(FreeCorner.Left).Fits(new Plot(House, 3).Styled(HouseStyle.Townhouse, Facing.South), town));
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(5, false)]
        public void RuinKind_ForSomeStoreys_FitsOnlyThose(int storeys, bool isFitting)
        {
            Plot house = new Plot(House, storeys).Styled(HouseStyle.Corner, Facing.South);

            Assert.AreEqual(isFitting, Ruin(FreeCorner.Left).ForStoreys(3, 4).Fits(house, TownWithStreets(Facing.South, Facing.West)));
        }

        [Test]
        public void Dealer_GivesHousesOfOneSizeTheFittingRuinsInTurn()
        {
            CityLayout row = RowOfHouses(3);
            var narrow = new RuinKind(HouseStyle.Row, (2f, 4f), FreeCorner.None);
            var fitting = new RuinKind(HouseStyle.Row, (4f, 4f), FreeCorner.None);
            var everywhere = new RuinedHousesSettings(true, new[] { new GroundRect(0f, 0f, 100f, 100f) });

            IReadOnlyDictionary<Plot, int> dealt = new RuinDealer(new[] { fitting, narrow, fitting }).Deal(row, everywhere);

            CollectionAssert.AreEqual(new[] { 0, 2, 0 }, row.Plots.Select(plot => dealt[plot]));
        }

        [Test]
        public void Dealer_LeavesAHouseThatNoRuinFitsWhole()
        {
            var everywhere = new RuinedHousesSettings(true, new[] { new GroundRect(0f, 0f, 100f, 100f) });

            Assert.IsEmpty(new RuinDealer(new[] { Ruin(FreeCorner.Left) }).Deal(RowOfHouses(2), everywhere));
        }

        private static CityLayout RowOfHouses(int count)
        {
            List<Plot> plots = Enumerable.Range(0, count).Select(number => new Plot(new GridRect(new GridPosition(number * 2, 4), 2, 2), 3)).ToList();
            return new CityLayout(new CityGrid(GridSize, GridSize, CellSize), new List<GridRect>(), plots);
        }

        [Test]
        public void Settings_CoverHousesByTheirMiddle()
        {
            // The house's middle lies at 12, 12.
            var beside = new GroundRect(13f, 11f, 20f, 20f);
            var around = new GroundRect(11f, 11f, 20f, 20f);

            Assert.IsTrue(new RuinedHousesSettings(true, new[] { beside, around }).Covers(Corner(Facing.South), CellSize));
            Assert.IsFalse(new RuinedHousesSettings(true, new[] { beside }).Covers(Corner(Facing.South), CellSize));
            Assert.IsFalse(new RuinedHousesSettings(false, new[] { around }).Covers(Corner(Facing.South), CellSize));
        }

        [Test]
        public void ShippedConfig_Loads()
        {
            Assert.DoesNotThrow(() => RuinedHousesConfig.Load());
        }
    }
}
