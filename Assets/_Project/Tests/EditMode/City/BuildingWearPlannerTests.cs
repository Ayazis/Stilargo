using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class BuildingWearPlannerTests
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

        private static BuildingWearSettings Everything()
        {
            return new BuildingWearSettings().WithRoofMoss(5, 1f, 2f);
        }

        [Test]
        public void RoofMoss_StaysOnThePlotWithinTheSizeRange()
        {
            BuildingWearPlan plan = new BuildingWearPlanner(Everything()).Plan(Street(), 3);

            Assert.That(plan.RoofMoss.Count, Is.InRange(0, 5));
            foreach (StreetDetailSpot moss in plan.RoofMoss)
            {
                Assert.That(moss.X, Is.InRange(CellSize, 4 * CellSize));
                Assert.That(moss.Z, Is.InRange(CellSize, 3 * CellSize));
                Assert.That(moss.SizeMetres, Is.InRange(1f, 2f));
            }
        }

        [Test]
        public void SameSeed_GivesTheSamePlan()
        {
            var planner = new BuildingWearPlanner(Everything());

            BuildingWearPlan first = planner.Plan(Street(), 7);
            BuildingWearPlan second = planner.Plan(Street(), 7);

            CollectionAssert.AreEqual(first.RoofMoss, second.RoofMoss);
        }

        [Test]
        public void Disabled_PlansNothing()
        {
            BuildingWearPlan plan = new BuildingWearPlanner(Everything().Disabled()).Plan(Street(), 1);

            Assert.IsEmpty(plan.RoofMoss);
        }

        [Test]
        public void Config_RejectsNegativeMossPatches()
        {
            var config = UnityEngine.JsonUtility.FromJson<BuildingWearConfig>("{\"maxRoofMossPatches\": -1}");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings());
        }

        [Test]
        public void Config_RejectsMaxMossSmallerThanMin()
        {
            var config = UnityEngine.JsonUtility.FromJson<BuildingWearConfig>("{\"minRoofMossMetres\": 3, \"maxRoofMossMetres\": 2}");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings());
        }
    }
}
