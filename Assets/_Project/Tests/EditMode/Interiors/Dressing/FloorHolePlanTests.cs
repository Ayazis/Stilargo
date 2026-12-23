using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Interiors.Dressing
{
    public sealed class FloorHolePlanTests
    {
        private const int SeedsToTry = 10;
        private const int FewestHoles = 2;
        private const float CellMetres = 0.5f;
        private const int ModelWidthCells = 6;
        private const int ModelDepthCells = 4;

        [Test]
        public void Dig_ShippedHouses_HaveSeveralHolesOnEveryFloor()
        {
            var counts = new List<int>();
            ForEveryHouse((layout, props) => counts.AddRange(layout.Floors.Select(floor => Holes(layout, floor, props).Count)));

            string found = $"Holes per floor: {string.Join(", ", counts)}";
            TestContext.WriteLine(found);
            Assert.That(counts.Min(), Is.GreaterThanOrEqualTo(FewestHoles), found);
        }

        [Test]
        public void Dig_AnyHole_HasNothingStandingOverIt()
        {
            ForEveryHouse((layout, props) =>
            {
                foreach (FloorLayout floor in layout.Floors)
                {
                    foreach (FloorArea hole in Holes(layout, floor, props))
                    {
                        Assert.IsFalse(floor.Furniture.Any(piece => hole.Overlaps(piece.Area)), "Furniture");
                        Assert.IsFalse(props.Any(piece => piece.Floor == floor.Index && !piece.Prop.IsStain && hole.Overlaps(piece.Area)), "Props");
                        Assert.IsFalse(floor.Walls.Any(wall => hole.IsCrossedBy(wall.Line, 0f)), "Walls");
                        Assert.IsFalse(floor.StairsUp != null && hole.Overlaps(floor.StairsUp.Area), "Stairs");
                    }
                }
            });
        }

        [Test]
        public void Dig_HolesNearEachOther_HaveDifferentShapes()
        {
            const float nearCells = 9f;
            ForEveryHouse((layout, props) =>
            {
                foreach (FloorLayout floor in layout.Floors)
                {
                    List<(FloorArea Model, FloorHoleShape Shape)> dug = Dug(layout, floor, props);
                    foreach ((FloorArea model, FloorHoleShape shape) in dug)
                    {
                        Assert.AreEqual(1, dug.Count(other => other.Shape == shape && Distance(other.Model, model) < nearCells), $"Hole {shape.Index + 1}");
                    }
                }
            });
        }

        [Test]
        public void Dig_UpstairsHoles_LeaveAWayRoundAndNeverLieWherePeopleStand()
        {
            ForEveryHouse((layout, props) =>
            {
                FloorLayout upstairs = layout.Floors[1];
                List<FloorArea> holes = Holes(layout, upstairs, props);
                Assert.IsTrue(FloorHolePlan.WalkOn(layout, upstairs, (props, CellMetres)).StaysWholeWith(holes));
                foreach (GridRect spot in RoomKeepClear.StandingSpots(layout, upstairs))
                {
                    Assert.IsFalse(holes.Any(hole => hole.Overlaps(spot)), $"Hole at {spot}");
                }
            });
        }

        [Test]
        public void Dig_NoShare_KeepsTheFloorWhole()
        {
            InteriorLayout layout = Planner().Plan(0);
            var plan = new FloorHolePlan(layout, Array.Empty<DressingPiece>(), (0f, CellMetres));

            Assert.IsTrue(Models(layout.Ground).All(model => plan.Dig(0, model) == null));
        }

        [Test]
        public void At_DifferentHouses_AreWetInDifferentPlaces()
        {
            FloorArea model = Models(Planner().Plan(0).Ground).First();

            Assert.Greater(Enumerable.Range(0, SeedsToTry).Select(seed => new FloorRot(Planner().Plan(seed).Ground).At(model)).Distinct().Count(), 1);
        }

        private static float Distance(FloorArea one, FloorArea other)
        {
            return (float)Math.Sqrt(Math.Pow(one.MiddleEast - other.MiddleEast, 2) + Math.Pow(one.MiddleNorth - other.MiddleNorth, 2));
        }

        private static List<FloorArea> Holes(InteriorLayout layout, FloorLayout floor, IReadOnlyList<DressingPiece> props)
        {
            return Dug(layout, floor, props).Select(hole => hole.Shape.In(hole.Model)).ToList();
        }

        private static List<(FloorArea Model, FloorHoleShape Shape)> Dug(InteriorLayout layout, FloorLayout floor, IReadOnlyList<DressingPiece> props)
        {
            var plan = new FloorHolePlan(layout, props, (StartHouseWearConfig.Load().FloorHoleShare, CellMetres));
            return Models(floor).Select(model => (model, plan.Dig(floor.Index, model))).Where(hole => hole.Item2 != null).ToList();
        }

        private static IEnumerable<FloorArea> Models(FloorLayout floor)
        {
            GridRect house = floor.Footprint;
            for (int x = house.Min.X; x + ModelWidthCells <= house.XMax; x += ModelWidthCells)
            {
                for (int y = house.Min.Y; y + ModelDepthCells <= house.YMax; y += ModelDepthCells)
                {
                    yield return new FloorArea((x, y), (x + ModelWidthCells, y + ModelDepthCells));
                }
            }
        }

        private static void ForEveryHouse(Action<InteriorLayout, IReadOnlyList<DressingPiece>> check)
        {
            StartHouseConfig config = StartHouseConfig.Load();
            StartHouseSettings settings = config.ToSettings();
            var dresser = new RoomDressingPlanner(RoomDressingConfig.Load(), settings, config.ToLook(settings));
            for (int seed = 0; seed < SeedsToTry; seed++)
            {
                InteriorLayout layout = Planner().Plan(seed);
                check(layout, dresser.Plan(layout, seed));
            }
        }

        private static InteriorLayoutPlanner Planner()
        {
            return new InteriorLayoutPlanner(StartHouseConfig.Load().ToSettings(), InteriorsConfig.Load().ToSettings());
        }
    }
}
