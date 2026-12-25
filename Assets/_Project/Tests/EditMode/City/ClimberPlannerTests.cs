using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City.Growth;
using Stilargo.Core.City.Remains;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class ClimberPlannerTests
    {
        private const float CellMetres = 0.25f;
        private const int Columns = 48;
        private const int Rows = 36;
        private const float MetresTolerance = 0.001f;

        [Test]
        public void BareWall_IsOvergrown()
        {
            Assert.IsNotEmpty(Plan(Heavy(), Face()));
        }

        [Test]
        public void Climbers_StandOnTheWallAndFaceTheStreet()
        {
            foreach (ClimberSpot spot in Plan(Heavy(), Face()))
            {
                Assert.AreEqual(4f, spot.Foot.Z, MetresTolerance, "the wall lies four metres in front of the middle");
                Assert.AreEqual(0f, spot.Foot.YawDegrees);
            }
        }

        // Growth from the eaves may meet what comes up from the ground, so the two are looked at apart.
        [TestCase(true)]
        [TestCase(false)]
        public void Climbers_OfOneKind_DoNotOverlap(bool isRooted)
        {
            List<ClimberSpot> spots = Plan(Heavy(), Face()).Where(spot => spot.IsRooted == isRooted).OrderBy(spot => spot.Foot.X).ToList();

            Assert.Greater(spots.Count, 1);
            for (int index = 1; index < spots.Count; index++)
            {
                float apart = spots[index].Foot.X - spots[index - 1].Foot.X;
                Assert.GreaterOrEqual(apart, ((spots[index].Patch.WidthMetres + spots[index - 1].Patch.WidthMetres) * 0.5f) - MetresTolerance);
            }
        }

        [Test]
        public void HangingClimbers_StartAtTheTopOfTheWall()
        {
            List<ClimberSpot> hanging = Plan(Heavy(), Face()).Where(spot => !spot.IsRooted).ToList();

            Assert.IsNotEmpty(hanging);
            Assert.IsTrue(hanging.All(spot => Math.Abs(spot.Foot.HeightMetres - (Rows * CellMetres)) < MetresTolerance));
        }

        [Test]
        public void Windows_StayClear()
        {
            const int WindowFirst = 20;
            const int WindowLast = 25;
            const int WindowBottom = 4;
            WallFace face = Face((column, row) => column >= WindowFirst && column <= WindowLast && row >= WindowBottom ? WallCell.Opening : WallCell.Wall);
            float windowWest = face.PointAt(WindowFirst, 0f).X;
            float windowEast = face.PointAt(WindowLast + 1, 0f).X;

            IReadOnlyList<ClimberSpot> spots = Plan(Heavy(), face);

            Assert.IsNotEmpty(spots);
            foreach (ClimberSpot spot in spots)
            {
                float half = spot.Patch.WidthMetres * 0.5f;
                bool isBeside = spot.Foot.X + half <= windowWest + MetresTolerance || spot.Foot.X - half >= windowEast - MetresTolerance;
                Assert.IsTrue(isBeside, "a climber stands under or over the window");
            }
        }

        [Test]
        public void Climbers_EndBelowTheEaves()
        {
            Assert.IsTrue(Plan(Heavy(), Face()).All(spot => spot.Patch.HeightMetres * spot.HeightScale <= (Rows * CellMetres) + MetresTolerance));
        }

        [Test]
        public void BareHouses_StayBare()
        {
            Assert.IsEmpty(Plan(new ClimberSettings().OnHouses(0f, 0f), Face()));
        }

        [Test]
        public void ManyHouses_AreGrownInTheirShares()
        {
            const int Houses = 400;
            IReadOnlyList<WallFace>[] houses = Enumerable.Range(0, Houses).Select(_ => (IReadOnlyList<WallFace>)new[] { Face() }).ToArray();

            int bare = houses.Select((house, index) => new ClimberPlanner(new ClimberSettings()).Plan(new[] { house }, index)).Count(spots => spots.Count == 0);

            Assert.AreEqual(1f - ClimberSettings.DefaultHeavyShare - ClimberSettings.DefaultLightShare, bare / (float)Houses, 0.07f);
        }

        [Test]
        public void SameSeed_GivesTheSamePlan()
        {
            CollectionAssert.AreEqual(Plan(Heavy(), Face()).Select(spot => (spot.Patch.Name, spot.Foot.X)), Plan(Heavy(), Face()).Select(spot => (spot.Patch.Name, spot.Foot.X)));
        }

        [Test]
        public void TurnedWall_RunsAlongTheOtherAxis()
        {
            WallFace east = Face(yawDegrees: 90f);

            Assert.IsTrue(Plan(Heavy(), east).All(spot => Math.Abs(spot.Foot.X - 4f) < MetresTolerance));
        }

        [Test]
        public void ShippedConfig_Loads()
        {
            Assert.DoesNotThrow(() => ClimbersConfig.Load());
        }

        private static ClimberSettings Heavy()
        {
            return new ClimberSettings().OnHouses(1f, 0f);
        }

        private static IReadOnlyList<ClimberSpot> Plan(ClimberSettings settings, WallFace face)
        {
            return new ClimberPlanner(settings).Plan(new[] { (IReadOnlyList<WallFace>)new[] { face } }, 5);
        }

        // A wall twelve metres wide and nine high, four metres in front of the house's middle.
        private static WallFace Face(Func<int, int, WallCell> cellAt = null, float yawDegrees = 0f)
        {
            WallCell[] cells = Enumerable.Range(0, Columns * Rows).Select(index => cellAt?.Invoke(index % Columns, index / Columns) ?? WallCell.Wall).ToArray();
            float[] reach = Enumerable.Repeat(4f, cells.Length).ToArray();
            return new WallFace(new GroundPose(0f, 0f, yawDegrees), (CellMetres, Columns, -Columns * CellMetres * 0.5f), cells, reach);
        }
    }
}
