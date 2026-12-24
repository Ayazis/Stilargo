using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.City.Ground;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class GroundWearPlannerTests
    {
        private const int Seed = 42;

        private CityLayout _layout;
        private GroundWearPlan _plan;

        [OneTimeSetUp]
        public void PlanTheShippedTown()
        {
            _layout = new CanalTownGenerator(Seed, TownConfig.Load().CanalTown).Generate().Layout;
            _plan = Plan(Array.Empty<GroundRect>());
        }

        [Test]
        public void Plan_CoversTheWholeMap()
        {
            Assert.AreEqual(_layout.Width * _layout.CellSize, _plan.Width * _plan.StepMetres, 0.01f);
            Assert.AreEqual(_layout.Height * _layout.CellSize, _plan.Depth * _plan.StepMetres, 0.01f);
        }

        [Test]
        public void MiddleOfTownStreets_StaysMostlyStone()
        {
            Assert.Greater(TownStreetCells(isMiddle: true).Average(BareStoneAt), 0.6f);
        }

        [Test]
        public void StreetEdges_AreMoreOvergrownThanTheMiddle()
        {
            Assert.Less(TownStreetCells(isMiddle: false).Average(BareStoneAt), TownStreetCells(isMiddle: true).Average(BareStoneAt) - 0.1f);
        }

        [Test]
        public void Lawns_AreMostlyGrassAndHaveNoCobbles()
        {
            Plot[] lawns = _layout.Plots.Where(plot => plot.Use == PlotUse.Meadow || plot.Use == PlotUse.Garden || plot.Use == PlotUse.Park).ToArray();
            CollectionAssert.IsNotEmpty(lawns);
            GroundWear[] middles = lawns.Select(plot => WearAt(plot.Area.Min.X + (plot.Area.Width / 2), plot.Area.Min.Y + (plot.Area.Height / 2))).ToArray();

            Assert.Greater(middles.Average(wear => wear.Grass), 0.8f);
            Assert.IsTrue(middles.All(wear => wear.BareStone < 0.01f));
        }

        [Test]
        public void Relief_StaysBetweenTheFlatGroundAndItsLimit()
        {
            for (float north = 0f; north < _layout.Height * _layout.CellSize; north += 3f)
            {
                for (float east = 0f; east < _layout.Width * _layout.CellSize; east += 3f)
                {
                    Assert.That(_plan.HeightAt(east, north), Is.InRange(0f, GroundWearSettings.DefaultMaxReliefMetres));
                }
            }
        }

        [Test]
        public void GroundUnderAFloor_IsFlatBareSoil()
        {
            var flat = new GroundRect(100f, 100f, 120f, 120f);
            GroundWearPlan plan = Plan(new[] { flat });

            Assert.AreEqual(0f, plan.HeightAt(110f, 110f));
            Assert.AreEqual(0f, plan.Nearest(110f, 110f).Grass);
            Assert.AreEqual(1f, plan.Nearest(110f, 110f).Soil);
        }

        [Test]
        public void SameSeed_GivesTheSameGround()
        {
            GroundWearPlan again = Plan(Array.Empty<GroundRect>());

            Assert.AreEqual(_plan.Nearest(80f, 90f), again.Nearest(80f, 90f));
            Assert.AreEqual(_plan.HeightAt(80f, 90f), again.HeightAt(80f, 90f));
        }

        [Test]
        public void ShippedFile_Loads()
        {
            Assert.DoesNotThrow(() => GroundWearConfig.Load());
        }

        [Test]
        public void TooMuchRelief_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroundWearSettings().WithRelief(0.5f));
        }

        private GroundWearPlan Plan(IReadOnlyList<GroundRect> flat)
        {
            return new GroundWearPlanner(new GroundWearSettings()).Plan(_layout, flat, Seed);
        }

        // Street cells within a few cells of a building: in the middle all four neighbours are street, at the edge not.
        private IEnumerable<GridPosition> TownStreetCells(bool isMiddle)
        {
            Plot[] buildings = _layout.Plots.Where(plot => plot.HasBuilding).ToArray();
            return _layout.RoadCells().Where(cell => IsMiddle(cell) == isMiddle && buildings.Any(plot => IsNear(plot.Area, cell)));
        }

        private bool IsMiddle(GridPosition cell)
        {
            return _layout.IsRoad(new GridPosition(cell.X + 1, cell.Y)) && _layout.IsRoad(new GridPosition(cell.X - 1, cell.Y))
                && _layout.IsRoad(new GridPosition(cell.X, cell.Y + 1)) && _layout.IsRoad(new GridPosition(cell.X, cell.Y - 1));
        }

        private static bool IsNear(GridRect area, GridPosition cell)
        {
            const int Cells = 3;
            return cell.X >= area.Min.X - Cells && cell.X < area.XMax + Cells && cell.Y >= area.Min.Y - Cells && cell.Y < area.YMax + Cells;
        }

        private float BareStoneAt(GridPosition cell)
        {
            return WearAt(cell.X, cell.Y).BareStone;
        }

        private GroundWear WearAt(int cellX, int cellY)
        {
            return _plan.Nearest((cellX + 0.5f) * _layout.CellSize, (cellY + 0.5f) * _layout.CellSize);
        }
    }
}
