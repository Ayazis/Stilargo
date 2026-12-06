using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class StreetDetailPlannerTests
    {
        private const float CellSize = 4f;

        // A 6 x 3 grid: road along the bottom row, one house above it facing south onto the road.
        private static CityLayout Street()
        {
            var grid = new CityGrid(6, 3, CellSize);
            for (int x = 0; x < 6; x++)
            {
                grid.MarkRoad(new GridPosition(x, 0));
            }

            var house = new Plot(new GridRect(new GridPosition(1, 1), 3, 2), 2).Styled(HouseStyle.Row, Facing.South);
            return new CityLayout(grid, new List<GridRect>(), new List<Plot> { house });
        }

        private static StreetDetailSettings Everything()
        {
            return new StreetDetailSettings()
                .WithWallGrime(1f)
                .WithGroundDecalChances(1f, 0f, 0f)
                .WithClutter(1f, 0.5f, new[] { "BarrelGroup" })
                .WithChimneySmoke(1f);
        }

        [Test]
        public void HouseFront_GetsGrimeFacingTheStreet()
        {
            StreetDetailPlan plan = new StreetDetailPlanner(Everything()).Plan(Street(), 1);

            Assert.AreEqual(1, plan.WallGrime.Count);
            StreetDetailSpot grime = plan.WallGrime[0];
            Assert.AreEqual(180f, grime.YawDegrees);
            Assert.AreEqual(CellSize, grime.Z, 0.001f);
            Assert.AreEqual(3 * CellSize, grime.SizeMetres, 0.001f);
        }

        [Test]
        public void Clutter_StandsOnThePavementInFrontOfTheHouse()
        {
            StreetDetailSpot clutter = new StreetDetailPlanner(Everything()).Plan(Street(), 1).Clutter[0];

            Assert.AreEqual(CellSize - 0.5f, clutter.Z, 0.001f);
            Assert.That(clutter.X, Is.InRange(CellSize, 4 * CellSize));
        }

        [Test]
        public void EveryRoadCell_GetsAPuddleAtFullChance()
        {
            StreetDetailPlan plan = new StreetDetailPlanner(Everything()).Plan(Street(), 1);

            Assert.AreEqual(6, plan.GroundDecals.Count);
            Assert.IsTrue(plan.GroundDecals.TrueForAll(spot => spot.Variant == (int)GroundDecalKind.Puddle && spot.Z < CellSize));
        }

        [Test]
        public void SameSeed_GivesSamePlan()
        {
            var settings = new StreetDetailSettings();
            StreetDetailPlan first = new StreetDetailPlanner(settings).Plan(Street(), 9);
            StreetDetailPlan second = new StreetDetailPlanner(settings).Plan(Street(), 9);

            CollectionAssert.AreEqual(first.GroundDecals, second.GroundDecals);
        }

        [Test]
        public void Disabled_PlansNothing()
        {
            StreetDetailPlan plan = new StreetDetailPlanner(Everything().Disabled()).Plan(Street(), 1);

            Assert.AreEqual(0, plan.WallGrime.Count + plan.GroundDecals.Count + plan.Clutter.Count + plan.ChimneySmoke.Count);
        }

        [Test]
        public void ChanceAboveOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StreetDetailSettings().WithChimneySmoke(1.5f));
        }

        [Test]
        public void ShippedFile_Loads()
        {
            Assert.IsTrue(StreetDetailConfig.Load().ClutterKinds.Count > 0);
        }
    }
}
