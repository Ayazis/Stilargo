using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantWanderTests
    {
        private const float Tolerance = 0.001f;
        private const float RadiusMetres = 10f;
        private const float PauseSeconds = 4f;

        private static readonly Vector3 Centre = new Vector3(100f, 0f, 50f);

        private static MutantWander CreateWander(IRandomSource random)
        {
            MutantSettings settings = new MutantSettings().WithWander(RadiusMetres, PauseSeconds);
            return new MutantWander(settings, random, Centre);
        }

        [Test]
        public void PatrolTo_WaitsAtEachPostAndIgnoresDrift()
        {
            Vector3 post = Centre + 3f * Vector3.UnitX;
            MutantWander guard = CreateWander(new FakeRandomSource(0f)).PatrolTo(post);
            guard.DriftHomeToward(Vector3.Zero);
            Assert.IsFalse(guard.TryNextDestination(0f, out _));
            Assert.IsTrue(guard.TryNextDestination(PauseSeconds, out Vector3 away));
            Assert.AreEqual(post, away);
            Assert.IsFalse(guard.TryNextDestination(0f, out _));
            Assert.IsTrue(guard.TryNextDestination(PauseSeconds, out Vector3 back));
            Assert.AreEqual(Centre, back);
        }

        [Test]
        public void TryNextDestination_PicksADestinationRightAway()
        {
            MutantWander wander = CreateWander(new FakeRandomSource(0.5f));

            Assert.IsTrue(wander.TryNextDestination(0f, out _));
        }

        [Test]
        public void TryNextDestination_StaysWithinTheWanderRadius()
        {
            MutantWander wander = CreateWander(new FakeRandomSource(0.99f));

            wander.TryNextDestination(0f, out Vector3 destination);

            Assert.LessOrEqual(GroundDistance.Between(Centre, destination), RadiusMetres + Tolerance);
        }

        [Test]
        public void TryNextDestination_UsesTheFullRadiusForTheLargestRoll()
        {
            // Angle 0 and the largest distance roll put the point straight along +X at the radius.
            MutantWander wander = CreateWander(new FakeRandomSource(1f, 0f, 1f));

            wander.TryNextDestination(0f, out Vector3 destination);

            Assert.AreEqual(Centre.X + RadiusMetres, destination.X, Tolerance);
            Assert.AreEqual(Centre.Z, destination.Z, Tolerance);
        }

        [Test]
        public void TryNextDestination_PausesBeforeTheNextDestination()
        {
            MutantWander wander = CreateWander(new FakeRandomSource(0.5f));
            wander.TryNextDestination(0f, out _);

            Assert.IsFalse(wander.TryNextDestination(PauseSeconds - 1f, out _));
            Assert.IsTrue(wander.TryNextDestination(1f, out _));
        }
    }
}
