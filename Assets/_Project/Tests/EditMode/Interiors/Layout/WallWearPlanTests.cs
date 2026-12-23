using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Interiors;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class WallWearPlanTests
    {
        private const int SeedsToTry = 10;
        private const int LongVariants = 3;
        private const float LeastPlasterShare = 0.3f;
        private const float MostPlasterShare = 0.9f;

        private static readonly GridRect House = new GridRect(new GridPosition(0, 0), 36, 28);
        private static readonly RoofOpening EastHalf = new RoofOpening(new[] { (0.5f, -0.1f), (1.1f, -0.1f), (1.1f, 1.1f), (0.5f, 1.1f) });

        [Test]
        public void Of_ModelsSideBySide_AgreeOnThePlasterAtTheirJoint()
        {
            foreach (IGrouping<(int, WallAxis, int), PlacedModule> wall in ShippedModules().GroupBy(module => module.Wall))
            {
                foreach (PlacedModule left in wall)
                {
                    foreach (PlacedModule right in wall.Where(module => module.Start == left.End))
                    {
                        Assert.AreEqual(left.IsHeldAtEnd, right.IsHeldAtStart, $"{left.Line} and {right.Line}");
                    }
                }
            }
        }

        [Test]
        public void Of_WallBesideAnOpening_IsBareThere()
        {
            foreach (IGrouping<(int, WallAxis, int), PlacedModule> wall in ShippedModules().GroupBy(module => module.Wall))
            {
                foreach (PlacedModule opening in wall.Where(module => module.Piece.Kind != WallPieceKind.Solid))
                {
                    Assert.IsFalse(wall.Any(module => module.End == opening.Start && module.IsHeldAtEnd), $"Before {opening.Line}");
                    Assert.IsFalse(wall.Any(module => module.Start == opening.End && module.IsHeldAtStart), $"After {opening.Line}");
                }
            }
        }

        [Test]
        public void Of_WhereAWallEnds_NoSheetShowsItsSawnOffEdge()
        {
            foreach (IGrouping<(int, WallAxis, int), PlacedModule> wall in ShippedModules().GroupBy(module => module.Wall))
            {
                Assert.IsFalse(wall.Any(module => module.IsHeldAtStart && wall.All(other => other.End != module.Start)), $"Start of {wall.Key}");
                Assert.IsFalse(wall.Any(module => module.IsHeldAtEnd && wall.All(other => other.Start != module.End)), $"End of {wall.Key}");
            }
        }

        [Test]
        public void Of_ShippedHouses_KeepAboutHalfTheirPlasterAndShowEveryWear()
        {
            List<PlacedModule> modules = ShippedModules();
            foreach (IGrouping<int, PlacedModule> house in modules.GroupBy(module => module.Seed))
            {
                List<PlacedModule> solid = house.Where(module => module.Piece.Kind == WallPieceKind.Solid).ToList();
                float plastered = solid.Where(module => module.HasSheet).Sum(module => module.Line.Length) / (float)solid.Sum(module => module.Line.Length);

                Assert.That(plastered, Is.InRange(LeastPlasterShare, MostPlasterShare), $"Seed {house.Key}");
            }

            foreach (WallWearKind kind in Enum.GetValues(typeof(WallWearKind)))
            {
                Assert.IsTrue(modules.Any(module => module.Wear.Kind == kind), $"No {kind} wall");
            }
        }

        [Test]
        public void Of_ShippedHouses_HaveHolesInSeveralInnerWalls()
        {
            var holed = new[] { WallWearKind.Holed, WallWearKind.HeldHoled, WallWearKind.EdgeHoled };
            List<int> counts = ShippedModules().Where(module => !module.Piece.IsExterior).GroupBy(module => module.Seed)
                .Select(house => house.Count(module => holed.Contains(module.Wear.Kind))).ToList();

            string found = $"Holes in inner walls per house: {string.Join(", ", counts)}";
            TestContext.WriteLine(found);
            Assert.That(counts.Min(), Is.GreaterThanOrEqualTo(4), found);
        }

        [Test]
        public void Of_LongModelsOfOneWearSideBySide_LookDifferent()
        {
            foreach (IGrouping<(int, WallAxis, int), PlacedModule> wall in ShippedModules().GroupBy(module => module.Wall))
            {
                List<PlacedModule> longest = wall.Where(module => module.Line.Length == WallModules.LongestCells).ToList();
                foreach (PlacedModule left in longest)
                {
                    foreach (PlacedModule right in longest.Where(module => module.Start == left.End && module.Wear.Kind == left.Wear.Kind))
                    {
                        Assert.AreNotEqual(left.Wear.Variant % LongVariants, right.Wear.Variant % LongVariants, $"{left.Line} and {right.Line}");
                    }
                }
            }
        }

        [Test]
        public void Of_TopStoreyUnderTheOpenRoof_IsRuined()
        {
            var plan = new WallWearPlan(new WallWearSettings(), EastHalf);

            Assert.AreEqual(WallWearKind.Ruined, WearOf(plan, Floor(1), 24).Kind);
            Assert.AreNotEqual(WallWearKind.Ruined, WearOf(plan, Floor(1), 4).Kind);
            Assert.AreNotEqual(WallWearKind.Ruined, WearOf(plan, Floor(0), 24).Kind);
        }

        [TestCase(0f)]
        [TestCase(1f)]
        public void Of_HoleShare_DecidesWhetherWallsHaveHoles(float share)
        {
            var plan = new WallWearPlan(new WallWearSettings().WithPlaster(0f, 0f).WithHoles(share, 0f, 0f), RoofOpening.None);

            Assert.AreEqual(share > 0f, WearOf(plan, Floor(0), 16).Kind == WallWearKind.Holed);
        }

        [TestCase(0f, WallWearKind.Bare)]
        [TestCase(1f, WallWearKind.Held)]
        public void Of_ExtremeShares_StripOrCoverTheWall(float share, WallWearKind expected)
        {
            var plan = new WallWearPlan(new WallWearSettings().WithPlaster(share, share).WithHoles(0f, 0f, 0f), RoofOpening.None);

            Assert.AreEqual(expected, WearOf(plan, Floor(0), 16).Kind);
        }

        [Test]
        public void Of_NoFloorOrPiece_Throws()
        {
            var plan = new WallWearPlan(new WallWearSettings(), RoofOpening.None);
            var line = new WallLine(new GridPosition(0, 0), 4, WallAxis.AlongX);

            Assert.Throws<ArgumentNullException>(() => plan.Of(null, new WallPiece(line, WallPieceKind.Solid), line));
            Assert.Throws<ArgumentNullException>(() => plan.Of(Floor(0), null, line));
        }

        private static WallWear WearOf(WallWearPlan plan, FloorLayout floor, int x)
        {
            var line = new WallLine(new GridPosition(x, 0), 4, WallAxis.AlongX);
            return plan.Of(floor, new WallPiece(line, WallPieceKind.Solid).Exterior(Facing.South), line);
        }

        private static FloorLayout Floor(int index)
        {
            var southWall = new WallPiece(new WallLine(House.Min, House.Width, WallAxis.AlongX), WallPieceKind.Solid).Exterior(Facing.South);
            return new FloorLayout(index, House, new[] { new LayoutRoom(House, new RoomKind("Hall", "Hall")) }).WithWalls(new[] { southWall });
        }

        private static List<PlacedModule> ShippedModules()
        {
            var planner = new InteriorLayoutPlanner(new StartHouseSettings().Validated(), ConfigFile.Read<InteriorsConfig>(InteriorsConfig.FileName).ToSettings());
            var plan = new WallWearPlan(StartHouseWearConfig.Load(), StartHouseShell.OpenRoof);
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
                            modules.Add(new PlacedModule((seed, floor.Index), (piece, line), plan.Of(floor, piece, line)));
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

            public PlacedModule((int Seed, int Floor) house, (WallPiece Piece, WallLine Line) place, WallWear wear)
            {
                Seed = house.Seed;
                _floor = house.Floor;
                Piece = place.Piece;
                Line = place.Line;
                Wear = wear;
            }

            public int Seed { get; }

            public WallPiece Piece { get; }

            public WallLine Line { get; }

            public WallWear Wear { get; }

            public bool HasSheet => Wear.Kind == WallWearKind.Island || IsHeld || IsEdge;

            public bool IsHeldAtStart => IsHeld || (IsEdge && Wear.IsMirrored == IsStartAtLeft);

            public bool IsHeldAtEnd => IsHeld || (IsEdge && Wear.IsMirrored != IsStartAtLeft);

            public int Start => IsAlongX ? Line.Start.X : Line.Start.Y;

            public int End => Start + Line.Length;

            /// <summary>One wall: the house and floor it is in, its direction and where it stands.</summary>
            public (int House, WallAxis Axis, int Across) Wall => ((Seed * 10) + _floor, Line.Axis, IsAlongX ? Line.Start.Y : Line.Start.X);

            private bool IsHeld => Wear.Kind == WallWearKind.Held || Wear.Kind == WallWearKind.HeldHoled;

            private bool IsEdge => Wear.Kind == WallWearKind.Edge || Wear.Kind == WallWearKind.EdgeHoled;

            private bool IsAlongX => Line.Axis == WallAxis.AlongX;

            // Seen from the model's front.
            private bool IsStartAtLeft => Piece.Front == Facing.South || Piece.Front == Facing.East;
        }
    }
}
