using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class BodyFinderTests
    {
        private const float SightMetres = 10f;
        private const float SearchSeconds = 5f;
        private static readonly Vector3 Here = Vector3.Zero;
        private static readonly Vector3 InView = 8f * Vector3.UnitZ;

        private FakeSightLine _line;
        private MutantSettings _settings;
        private MutantBodies _bodies;
        private FakeFallenMutant _fallen;
        private MutantMind _mind;
        private BodyFinder _finder;

        [SetUp]
        public void SetUp()
        {
            _line = new FakeSightLine();
            _settings = new MutantSettings()
                .WithDetection(1f, 1f, SearchSeconds)
                .WithBodies(new BodySettings().WithDiscovery(SightMetres, 1.5f));
            _bodies = new MutantBodies(_settings.Bodies, _line);
            _fallen = new FakeFallenMutant { Position = InView };
            _mind = CreateMind(Array.Empty<ICombatTarget>());
            _finder = new BodyFinder(_mind, _bodies, _settings.Bodies);
        }

        [Test]
        public void ABodyInView_IsInvestigated()
        {
            _bodies.Add(_fallen);

            _finder.Look(Here);

            Assert.AreEqual(MutantAlert.Investigating, _mind.Alert);
            Assert.AreEqual(InView, _mind.SearchPoint);
            Assert.Greater(_mind.Suspicion, 0f);
        }

        [Test]
        public void ABodyOutOfRangeBehindOrBlocked_IsNotNoticed()
        {
            _bodies.Add(_fallen);

            _fallen.Position = (SightMetres + 1f) * Vector3.UnitZ;
            _finder.Look(Here);
            _fallen.Position = -InView;
            _finder.Look(Here);
            _fallen.Position = InView;
            _line.IsBlocked = true;
            _finder.Look(Here);

            Assert.IsTrue(_mind.IsUnaware);
        }

        [Test]
        public void EachMutant_InvestigatesTheSameBodyOnlyOnce()
        {
            _bodies.Add(_fallen);
            _finder.Look(Here);
            _mind.Tick(Here, SearchSeconds);
            Assert.IsTrue(_mind.IsUnaware);

            _finder.Look(Here);
            Assert.IsTrue(_mind.IsUnaware);

            MutantMind other = CreateMind(Array.Empty<ICombatTarget>());
            new BodyFinder(other, _bodies, _settings.Bodies).Look(Here);
            Assert.IsTrue(other.IsSearching);
        }

        [Test]
        public void ACarriedBody_IsNotNoticedUntilItLiesInTheOpenAgain()
        {
            MutantBody body = _bodies.Add(_fallen);
            body.PickUp();
            _finder.Look(Here);
            Assert.IsTrue(_mind.IsUnaware);

            body.PutDown(InView);
            _finder.Look(Here);
            Assert.IsTrue(_mind.IsSearching);
        }

        [Test]
        public void AHiddenBody_IsNeverNoticed()
        {
            MutantBody body = _bodies.Add(_fallen);
            body.PickUp();
            body.Hide();

            _finder.Look(Here);

            Assert.IsTrue(_mind.IsUnaware);
        }

        [Test]
        public void AChasingMutant_LeavesTheBodyForLater()
        {
            var prey = new FakeCombatTarget(5f * Vector3.UnitZ, 100f);
            MutantMind hunter = CreateMind(new ICombatTarget[] { prey });
            var finder = new BodyFinder(hunter, _bodies, _settings.Bodies);
            _bodies.Add(_fallen);
            hunter.Tick(Here, 1f);
            Assert.IsTrue(hunter.IsChasing);
            finder.Look(Here);
            Assert.AreEqual(prey.Position, hunter.SearchPoint);

            prey.Position = 100f * Vector3.UnitZ;
            hunter.Tick(Here, 1f);
            finder.Look(Here);
            Assert.AreEqual(InView, hunter.SearchPoint);
        }

        [Test]
        public void AnUnconsciousMutant_IsWokenOnceTheFinderReachesIt()
        {
            _fallen.IsUnconscious = true;
            _bodies.Add(_fallen);

            _finder.Look(Here);
            Assert.IsTrue(_fallen.IsDown, "Seen from afar it sleeps on.");

            _finder.Look(InView - Vector3.UnitZ);
            Assert.IsFalse(_fallen.IsDown);
        }

        private MutantMind CreateMind(ICombatTarget[] prey)
        {
            var senses = new MutantSenses(_settings, _line, new FakeShelters());
            senses.Face(Vector3.UnitZ);
            return new MutantMind(senses, _settings, prey);
        }
    }
}
