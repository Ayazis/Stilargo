using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Intel;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Intel
{
    public sealed class LastKnownSightingsTests
    {
        private const float Lifetime = 60f;

        private static readonly Vector3 SeenSpot = new Vector3(5f, 0f, 5f);
        private static readonly Vector3 HiddenSpot = new Vector3(50f, 0f, 50f);

        private ToggleVisibility _sight;
        private FakeSightingSources _sources;
        private FakeCombatTarget _enemy;
        private LastKnownSightings _sightings;

        [SetUp]
        public void SetUp()
        {
            _sight = new ToggleVisibility();
            _sight.Hide(HiddenSpot);
            _sources = new FakeSightingSources();
            _enemy = new FakeCombatTarget(SeenSpot, 10f);
            _sources.Enemies.Add(_enemy);
            _sightings = new LastKnownSightings(new IntelSettings().WithLastKnownMarkerSeconds(Lifetime), _sight, _sources);
        }

        [Test]
        public void EnemyInSight_HasNoMarker()
        {
            _sightings.Tick(1f);

            Assert.AreEqual(0, _sightings.Markers.Count);
        }

        [Test]
        public void EnemyLeavesSight_MarkerStaysWhereItWasSeen()
        {
            _sightings.Tick(1f);
            _sight.Hide(SeenSpot);
            _enemy.Position = HiddenSpot;

            _sightings.Tick(1f);

            Assert.AreEqual(1, _sightings.Markers.Count);
            Assert.AreEqual(SeenSpot, _sightings.Markers[0].Position);
        }

        [Test]
        public void Marker_ExpiresAfterItsLifetime()
        {
            LeaveSight();

            _sightings.Tick(Lifetime + 1f);

            Assert.AreEqual(0, _sightings.Markers.Count);
        }

        [Test]
        public void Marker_GoesWhenTheSpotIsSeenAgainEmpty()
        {
            LeaveSight();
            Assert.AreEqual(1, _sightings.Markers.Count);

            _sight.Show(SeenSpot);

            _sightings.Tick(1f);

            Assert.AreEqual(0, _sightings.Markers.Count);
        }

        [Test]
        public void EnemySeenElsewhere_MarkerMovesWithIt()
        {
            LeaveSight();
            var visibleSpot = new Vector3(-5f, 0f, -5f);
            _enemy.Position = visibleSpot;

            _sightings.Tick(1f);

            Assert.AreEqual(0, _sightings.Markers.Count);
        }

        [Test]
        public void Markers_OldestFirst_EqualAgesKeepTheOrderTheEnemiesWereFirstSeen()
        {
            var secondSpot = new Vector3(5f, 0f, -5f);
            var thirdSpot = new Vector3(-5f, 0f, 5f);
            var second = new FakeCombatTarget(secondSpot, 10f);
            var third = new FakeCombatTarget(thirdSpot, 10f);
            _sources.Enemies.Add(second);
            _sources.Enemies.Add(third);
            LeaveSight();
            _sight.Hide(secondSpot);
            _sight.Hide(thirdSpot);
            second.Position = HiddenSpot;
            third.Position = HiddenSpot;

            _sightings.Tick(1f);

            Assert.AreEqual(3, _sightings.Markers.Count);
            Assert.AreEqual(SeenSpot, _sightings.Markers[0].Position);
            Assert.AreEqual(secondSpot, _sightings.Markers[1].Position);
            Assert.AreEqual(thirdSpot, _sightings.Markers[2].Position);
        }

        private void LeaveSight()
        {
            _sightings.Tick(1f);
            _sight.Hide(SeenSpot);
            _enemy.Position = HiddenSpot;
            _sightings.Tick(1f);
        }
    }
}
