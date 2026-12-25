using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.City.Growth;
using Stilargo.Core.City.Remains;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class WoodlandPlannerTests
    {
        private const int Size = 60;
        private const float CellMetres = 2f;
        private const int StreetSouth = 20;
        private const int StreetNorth = 24;
        private const float MetresTolerance = 0.001f;
        private static readonly GroundRect Meadow = new GroundRect(0f, StreetNorth * CellMetres, Size * CellMetres, Size * CellMetres);

        [Test]
        public void Wood_StandsOnTheOpenPlot()
        {
            List<TreeSpot> wood = Wood(Plan(Site(PlotUse.Meadow)));

            Assert.Greater(wood.Count, 10);
        }

        [Test]
        public void Crowns_CoverNoMoreThanTheirShare()
        {
            float covered = Wood(Plan(Site(PlotUse.Meadow))).Sum(tree => tree.Crown.SquareMetres);

            Assert.LessOrEqual(covered, Meadow.Width * Meadow.Depth * WoodlandSettings.DefaultMaxCrownShare);
        }

        [Test]
        public void StandingTrees_CountTowardsTheShareAndKeepTheirRoom()
        {
            var old = new Crown(new GroundPose(60f, 90f, 0f), 5f);

            List<TreeSpot> wood = Wood(Plan(Site(PlotUse.Meadow, standing: new[] { old })));

            Assert.IsTrue(wood.All(tree => tree.Crown.Foot.DistanceTo(old.Foot) > old.RadiusMetres));
        }

        [Test]
        public void Square_HasTreesAlongItsEdgesOnly()
        {
            List<TreeSpot> trees = Wood(Plan(Site(PlotUse.Plaza)));

            Assert.IsNotEmpty(trees);
            Assert.IsTrue(trees.All(tree => ToEdge(tree.Crown.Foot, Meadow) <= WoodlandSettings.DefaultSquareEdgeMetres));
        }

        [Test]
        public void Water_StaysOpen()
        {
            Assert.IsEmpty(Plan(Site(PlotUse.Water)));
        }

        [Test]
        public void Street_HasTreesOnItsNorthSideOnly()
        {
            List<TreeSpot> trees = StreetTrees(Plan(Site(PlotUse.Meadow)));

            Assert.IsNotEmpty(trees);
            Assert.IsTrue(trees.All(tree => tree.Crown.Foot.Z > (StreetSouth + StreetNorth) * CellMetres * 0.5f));
        }

        [Test]
        public void StreetTrees_LeaveAPathFourMetresWide()
        {
            const float PathMetres = 4f;

            Assert.IsTrue(StreetTrees(Plan(Site(PlotUse.Meadow))).All(tree => tree.Crown.Foot.Z - (StreetSouth * CellMetres) >= PathMetres));
        }

        [Test]
        public void Lamps_StayClearOfLeaves()
        {
            GroundPose[] lamps = Enumerable.Range(0, 12).Select(index => new GroundPose(index * 10f, 70f, 0f)).ToArray();

            IReadOnlyList<TreeSpot> trees = Plan(Site(PlotUse.Meadow, lamps));

            Assert.IsNotEmpty(trees);
            Assert.IsTrue(trees.All(tree => lamps.All(lamp =>
                tree.Crown.Foot.DistanceTo(lamp) >= tree.Crown.RadiusMetres + WoodlandSettings.DefaultLampClearanceMetres - MetresTolerance)));
        }

        [Test]
        public void KeptClear_StaysClear()
        {
            var entry = new GroundRect(50f, 70f, 60f, 80f);
            var ground = new RemainsSite(Town(PlotUse.Meadow), new[] { entry });
            var site = new WoodlandSite(ground, Array.Empty<GroundPose>(), Array.Empty<Crown>());

            Assert.IsTrue(Plan(site).All(tree => tree.Crown.Foot.DistanceTo(entry) >= WoodlandSettings.DefaultEntryClearanceMetres));
        }

        [Test]
        public void SameSeed_GivesTheSameWoods()
        {
            CollectionAssert.AreEqual(
                Plan(Site(PlotUse.Meadow)).Select(tree => (tree.Tree, tree.Crown.Foot.X, tree.Crown.Foot.Z)),
                Plan(Site(PlotUse.Meadow)).Select(tree => (tree.Tree, tree.Crown.Foot.X, tree.Crown.Foot.Z)));
        }

        [Test]
        public void Disabled_PlansNothing()
        {
            Assert.IsEmpty(new WoodlandPlanner(new WoodlandSettings().Enabled(false)).Plan(Site(PlotUse.Meadow), 3));
        }

        [Test]
        public void EveryTree_HasACrownSize()
        {
            foreach (WildTree tree in Enum.GetValues(typeof(WildTree)))
            {
                Assert.Greater(CrownSizes.RadiusMetres(tree), 0f);
            }
        }

        [Test]
        public void ShippedConfig_Loads()
        {
            Assert.DoesNotThrow(() => WoodlandConfig.Load());
        }

        private static IReadOnlyList<TreeSpot> Plan(WoodlandSite site)
        {
            return new WoodlandPlanner(new WoodlandSettings()).Plan(site, 3);
        }

        private static List<TreeSpot> Wood(IEnumerable<TreeSpot> trees)
        {
            return trees.Where(tree => tree.Crown.Foot.Z >= Meadow.MinZ).ToList();
        }

        private static List<TreeSpot> StreetTrees(IEnumerable<TreeSpot> trees)
        {
            return trees.Where(tree => tree.Crown.Foot.Z < Meadow.MinZ).ToList();
        }

        private static float ToEdge(GroundPose foot, GroundRect area)
        {
            return Math.Min(Math.Min(foot.X - area.MinX, area.MaxX - foot.X), Math.Min(foot.Z - area.MinZ, area.MaxZ - foot.Z));
        }

        private static WoodlandSite Site(PlotUse north, GroundPose[] lamps = null, Crown[] standing = null)
        {
            var ground = new RemainsSite(Town(north), Array.Empty<GroundRect>());
            return new WoodlandSite(ground, lamps ?? Array.Empty<GroundPose>(), standing ?? Array.Empty<Crown>());
        }

        // A house south of a street four cells wide, and open ground of the given use across it.
        private static CityLayout Town(PlotUse north)
        {
            var grid = new CityGrid(Size, Size, CellMetres);
            for (int y = StreetSouth; y < StreetNorth; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    grid.MarkRoad(new GridPosition(x, y));
                }
            }

            var plots = new[]
            {
                new Plot(new GridRect(new GridPosition(0, 0), Size, StreetSouth), 2).Styled(HouseStyle.Row, Facing.North),
                new Plot(new GridRect(new GridPosition(0, StreetNorth), Size, Size - StreetNorth), 1, north)
            };
            return new CityLayout(grid, Array.Empty<GridRect>(), plots);
        }
    }
}
