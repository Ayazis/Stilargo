using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Mutants;
using Stilargo.Tests.EditMode.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class SightFanTests
    {
        private const int Rays = 32;
        private const float ViewAngleDegrees = 120f;
        private const float RangeMetres = 25f;
        private const float CloseMetres = 1f;
        private const float DividingWallX = 4f;
        private const float ToleranceMetres = 0.1f;

        private static readonly Vector3 InWestRoom = new Vector3(1f, 0f, 2.5f);

        private static MutantSenses SensesWith(ISightLine sightLine, Vector3 facing)
        {
            MutantSettings settings = new MutantSettings()
                .WithBody(60f, 1f, RangeMetres)
                .WithSenses(ViewAngleDegrees, 4f, 12f)
                .WithDetection(CloseMetres, 1.6f, 10f);
            var senses = new MutantSenses(settings, sightLine, new FakeShelters());
            senses.Face(facing);
            return senses;
        }

        private static Vector3[] Trace(MutantSenses senses, Vector3 eye)
        {
            var fan = new SightFan(Rays);
            fan.Trace(senses, eye);
            return fan.Outline.ToArray();
        }

        private static float DegreesOff(Vector3 facing, Vector3 point)
        {
            return MathF.Acos(Math.Clamp(Vector3.Dot(facing, Vector3.Normalize(point)), -1f, 1f)) * 180f / MathF.PI;
        }

        // The test house has no outer walls, so rays may also leave it before they get to the dividing wall.
        private static Vector3[] TowardsTheDividingWall(Vector3[] outline)
        {
            const float SteepestSlope = 0.8f;
            return outline.Where(point => MathF.Abs(point.Z - InWestRoom.Z) < SteepestSlope * (point.X - InWestRoom.X)).ToArray();
        }

        [Test]
        public void ACalmMutantSeesFarOnlyInItsViewAngle()
        {
            Vector3[] outline = Trace(SensesWith(new FakeSightLine(), Vector3.UnitX), Vector3.Zero);

            Vector3[] far = outline.Where(point => point.Length() > CloseMetres + ToleranceMetres).ToArray();
            Assert.AreEqual(Rays, far.Length);
            Assert.IsTrue(far.All(point => MathF.Abs(point.Length() - RangeMetres) < ToleranceMetres));
            Assert.AreEqual(ViewAngleDegrees * 0.5f, far.Max(point => DegreesOff(Vector3.UnitX, point)), 0.2f);
        }

        [Test]
        public void ACalmMutantNoticesOnlyWhatIsCloseBehindIt()
        {
            Vector3[] outline = Trace(SensesWith(new FakeSightLine(), Vector3.UnitX), Vector3.Zero);

            Assert.AreEqual(-CloseMetres, outline.Min(point => point.X), ToleranceMetres);
        }

        [Test]
        public void AnAlertMutantSeesAllAround()
        {
            MutantSenses senses = SensesWith(new FakeSightLine(), Vector3.UnitX);
            senses.ConfirmSight();

            Vector3[] outline = Trace(senses, Vector3.Zero);

            Assert.AreEqual(Rays, outline.Length);
            Assert.IsTrue(outline.All(point => MathF.Abs(point.Length() - RangeMetres) < ToleranceMetres));
        }

        [Test]
        public void AWallCutsTheViewOff()
        {
            HouseDoors doors = DoorTestKit.Doors();
            DoorTestKit.Inside(doors).TryClose();

            Vector3[] outline = TowardsTheDividingWall(Trace(SensesWith(new HouseSightLine(doors), Vector3.UnitX), InWestRoom));

            Assert.IsTrue(outline.All(point => point.X <= DividingWallX));
            Assert.AreEqual(DividingWallX, outline.Max(point => point.X), ToleranceMetres);
        }

        [Test]
        public void AnOpenDoorLetsTheViewThroughOnlyWhereTheDoorIs()
        {
            HouseDoors doors = DoorTestKit.Doors();
            var sightLine = new HouseSightLine(doors);

            Vector3[] outline = TowardsTheDividingWall(Trace(SensesWith(sightLine, Vector3.UnitX), InWestRoom));

            Vector3[] beyond = outline.Where(point => point.X > DividingWallX + ToleranceMetres).ToArray();
            Assert.IsNotEmpty(beyond);
            Assert.IsTrue(beyond.All(point => sightLine.IsClear(InWestRoom, point)));
            // The doorway spans z 2 to 3, three metres ahead, so its edges are seen at a slope of a half in three.
            Assert.IsTrue(beyond.All(point => MathF.Abs(point.Z - InWestRoom.Z) <= (0.5f / 3f * (point.X - InWestRoom.X)) + ToleranceMetres));
        }

        [Test]
        public void TheEdgeOfAWallIsFoundBetweenTwoRays()
        {
            Vector3[] outline = Trace(SensesWith(new WallAheadOnTheLeft(), Vector3.UnitZ), Vector3.Zero);

            float nearestToEdge = outline.Where(point => point.Z > WallAheadOnTheLeft.WallZ + ToleranceMetres).Min(point => point.X);
            Assert.AreEqual(0f, nearestToEdge, RangeMetres * 0.01f);
        }

        [Test]
        public void TooFewRaysAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SightFan(1));
        }

        /// <summary>The door test house, seen the way the fog of war traces it.</summary>
        private sealed class HouseSightLine : ISightLine
        {
            private const float EyeHeightMetres = 1.6f;
            private readonly VisibilityGrid _grid = new VisibilityGrid(16, 16, 1f);

            public HouseSightLine(HouseDoors doors)
            {
                _grid.UseInterior(new InteriorSight(DoorTestKit.Layout(), new StartHouseSettings().WithGrid(1f, 3.5f), new WorldPoint(0f, 0f))
                    .WithDoors(doors));
            }

            public bool IsClear(Vector3 from, Vector3 to)
            {
                return _grid.HasLineOfSight(from, to, EyeHeightMetres);
            }
        }

        private sealed class WallAheadOnTheLeft : ISightLine
        {
            public const float WallZ = 5f;

            public bool IsClear(Vector3 from, Vector3 to)
            {
                return to.Z < WallZ || to.X >= 0f;
            }
        }
    }
}
