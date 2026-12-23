using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class WallWearPlanTests
    {
        private const int SeedsToTry = 10;
        private const int CalmVariants = 4;
        private const float LeastCalmShare = 0.7f;

        private static readonly GridRect House = new GridRect(new GridPosition(0, 0), 36, 28);

        [Test]
        public void Of_LossesOnOneWall_NeverTouch()
        {
            foreach (IGrouping<(int, WallAxis, int), PlacedModule> wall in ShippedModules().GroupBy(module => module.Wall))
            {
                List<PlacedModule> worn = wall.Where(module => module.Wear.Kind != WallWearKind.Calm).OrderBy(module => module.Start).ToList();
                for (int index = 1; index < worn.Count; index++)
                {
                    Assert.That(worn[index].Start, Is.GreaterThan(worn[index - 1].End), $"{worn[index - 1].Line} and {worn[index].Line}");
                }
            }
        }

        [Test]
        public void Of_LongCalmModelsSideBySide_LookDifferent()
        {
            foreach (IGrouping<(int, WallAxis, int), PlacedModule> wall in ShippedModules().GroupBy(module => module.Wall))
            {
                List<PlacedModule> calm = wall.Where(module => module.Wear.Kind == WallWearKind.Calm && module.Line.Length == WallModules.LongestCells).ToList();
                foreach (PlacedModule left in calm)
                {
                    foreach (PlacedModule right in calm.Where(module => module.Start == left.End))
                    {
                        Assert.AreNotEqual(left.Wear.Variant % CalmVariants, right.Wear.Variant % CalmVariants, $"{left.Line} and {right.Line}");
                    }
                }
            }
        }

        [Test]
        public void Of_ShippedHouses_AreMostlyCalmButNeverWhole()
        {
            foreach (IGrouping<int, PlacedModule> house in ShippedModules().GroupBy(module => module.Seed))
            {
                Assert.That(house.Count(module => module.Wear.Kind == WallWearKind.Calm) / (float)house.Count(), Is.GreaterThan(LeastCalmShare), $"Seed {house.Key}");
                Assert.IsTrue(house.Any(module => module.Wear.Kind == WallWearKind.Broken), $"Seed {house.Key}");
            }
        }

        [TestCase(Facing.South, 32, 0, WallAxis.AlongX, true)]
        [TestCase(Facing.East, 36, 0, WallAxis.AlongY, false)]
        [TestCase(Facing.North, 0, 28, WallAxis.AlongX, true)]
        [TestCase(Facing.West, 0, 24, WallAxis.AlongY, false)]
        public void Of_BothWallsOfABrokenHouseCorner_LoseTheirPlasterAtThatCorner(Facing outward, int x, int y, WallAxis axis, bool isMirrored)
        {
            WallWear wear = WearOf(new WallLine(new GridPosition(x, y), 4, axis), outward);

            Assert.AreEqual(WallWearKind.Corner, wear.Kind);
            Assert.AreEqual(isMirrored, wear.IsMirrored);
        }

        [TestCase(Facing.South, 0, 0, WallAxis.AlongX)]
        [TestCase(Facing.East, 36, 24, WallAxis.AlongY)]
        [TestCase(Facing.South, 28, 0, WallAxis.AlongX)]
        public void Of_TheOtherCornersAndTheWallNextToABrokenOne_HaveNoCornerLoss(Facing outward, int x, int y, WallAxis axis)
        {
            Assert.AreEqual(WallWearKind.Calm, WearOf(new WallLine(new GridPosition(x, y), 4, axis), outward).Kind);
        }

        [Test]
        public void Of_AnInnerWallThatReachesACorner_IsNoHouseCorner()
        {
            var line = new WallLine(new GridPosition(32, 0), 4, WallAxis.AlongX);

            WallWear wear = WallWearPlan.Of(Floor(), new WallPiece(line, WallPieceKind.Solid), line);

            Assert.AreNotEqual(WallWearKind.Corner, wear.Kind);
        }

        [Test]
        public void Of_NoFloorOrPiece_Throws()
        {
            var line = new WallLine(new GridPosition(0, 0), 4, WallAxis.AlongX);

            Assert.Throws<ArgumentNullException>(() => WallWearPlan.Of(null, new WallPiece(line, WallPieceKind.Solid), line));
            Assert.Throws<ArgumentNullException>(() => WallWearPlan.Of(Floor(), null, line));
        }

        private static WallWear WearOf(WallLine line, Facing outward)
        {
            return WallWearPlan.Of(Floor(), new WallPiece(line, WallPieceKind.Solid).Exterior(outward), line);
        }

        private static FloorLayout Floor()
        {
            return new FloorLayout(0, House, new[] { new LayoutRoom(House, new RoomKind("Hall", "Hall")) });
        }

        private static List<PlacedModule> ShippedModules()
        {
            var planner = new InteriorLayoutPlanner(new StartHouseSettings().Validated(), ConfigFile.Read<InteriorsConfig>(InteriorsConfig.FileName).ToSettings());
            var modules = new List<PlacedModule>();
            for (int seed = 0; seed < SeedsToTry; seed++)
            {
                foreach (FloorLayout floor in planner.Plan(seed).Floors)
                {
                    foreach (WallPiece piece in floor.Walls)
                    {
                        int offset = 0;
                        foreach (int cells in RoomSides.Of(floor, piece).SelectMany(run => WallModules.Fill(run.Line.Length)))
                        {
                            WallLine line = piece.Line.Part(offset, cells);
                            modules.Add(new PlacedModule(seed, floor.Index, line, WallWearPlan.Of(floor, piece, line)));
                            offset += cells;
                        }
                    }
                }
            }

            return modules;
        }

        private sealed class PlacedModule
        {
            private readonly int _floor;

            public PlacedModule(int seed, int floor, WallLine line, WallWear wear)
            {
                Seed = seed;
                _floor = floor;
                Line = line;
                Wear = wear;
            }

            public int Seed { get; }

            public WallLine Line { get; }

            public WallWear Wear { get; }

            public int Start => IsAlongX ? Line.Start.X : Line.Start.Y;

            public int End => Start + Line.Length;

            /// <summary>One wall: the house and floor it is in, its direction and where it stands.</summary>
            public (int House, WallAxis Axis, int Across) Wall => ((Seed * 10) + _floor, Line.Axis, IsAlongX ? Line.Start.Y : Line.Start.X);

            private bool IsAlongX => Line.Axis == WallAxis.AlongX;
        }
    }
}
