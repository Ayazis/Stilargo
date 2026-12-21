using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Mutants;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantMindTests
    {
        private FakeCombatTarget _human;
        private MutantMind _mind;
        private FakeSightLine _line;
        private static readonly Vector3 Here = Vector3.Zero;

        [SetUp]
        public void Prepare()
        {
            _human = new FakeCombatTarget(5f * Vector3.UnitZ, 100f);
            _line = new FakeSightLine();
            var settings = new MutantSettings().WithDetection(1f, 2f, 10f).WithHearing(40f, 0.5f, 0.25f);
            var senses = new MutantSenses(settings, _line, new FakeShelters());
            _mind = new MutantMind(senses, settings, new[] { _human });
        }

        [Test]
        public void SeeingPrey_RequiresConfirmationBeforeCombat()
        {
            Assert.IsTrue(_mind.IsUnaware);
            _mind.Tick(Here, 1f);
            Assert.AreEqual(0.5f, _mind.Suspicion);
            Assert.IsTrue(_mind.IsSearching);
            Assert.IsFalse(_mind.Allows(Here, _human));
            _mind.Tick(Here, 1f);
            Assert.IsTrue(_mind.IsChasing);
            Assert.IsTrue(_mind.Senses.IsAlert);
            Assert.IsTrue(_mind.Allows(Here, _human));
        }

        [Test]
        public void HiddenPrey_DoesNotMoveTheRememberedSearchPoint()
        {
            Vector3 lastSeen = _human.Position;
            _mind.Tick(Here, 2f);
            _line.IsBlocked = true;
            _human.Position += Vector3.UnitX;
            Assert.IsFalse(_mind.Allows(Here, _human));
            _mind.Tick(Here, 5f);
            Assert.AreEqual(lastSeen, _mind.SearchPoint);
            Assert.IsTrue(_mind.IsSearching);
            Assert.AreEqual(0.5f, _mind.Suspicion);
            _mind.Tick(Here, 5f);
            Assert.IsTrue(_mind.IsUnaware);
            Assert.AreEqual(0f, _mind.Suspicion);
        }

        [Test]
        public void LosingSightForLongEnough_EndsTheHuntEvenWhileStillSearching()
        {
            _mind.Tick(Here, 2f);
            _line.IsBlocked = true;
            Assert.IsTrue(_mind.IsHuntingPrey);
            _mind.Tick(Here, 3f);
            Assert.IsTrue(_mind.IsHuntingPrey);
            _mind.Tick(Here, 4f);
            Assert.IsTrue(_mind.IsSearching);
            Assert.IsFalse(_mind.IsHuntingPrey, "Past the lose-track time it only investigates, which never breaks doors.");
        }

        [Test]
        public void TheAlertShowsCalmThenInvestigatingThenChasingAndFadesOnceSightIsLost()
        {
            Assert.AreEqual(MutantAlert.Calm, _mind.Alert);
            _mind.Tick(Here, 1f);
            Assert.AreEqual(MutantAlert.Investigating, _mind.Alert);
            _mind.Tick(Here, 1f);
            Assert.AreEqual(MutantAlert.Chasing, _mind.Alert);
            Assert.AreEqual(1f, _mind.InterestFraction);

            _line.IsBlocked = true;
            _mind.Tick(Here, 5f);
            Assert.AreEqual(MutantAlert.Investigating, _mind.Alert);
            Assert.AreEqual(0.5f, _mind.InterestFraction, 0.001f);
            _mind.Tick(Here, 5f);
            Assert.AreEqual(MutantAlert.Calm, _mind.Alert, "Interest is gone.");
            Assert.AreEqual(0f, _mind.InterestFraction);
        }

        [Test]
        public void HearingAloneNeverCountsAsHuntingPrey()
        {
            _mind.Hear(Here, _human.Position, 40f);
            Assert.IsTrue(_mind.IsSearching);
            Assert.IsFalse(_mind.IsHuntingPrey);
        }

        [Test]
        public void LowerExposure_ReducesRangeAndSlowsDetection()
        {
            _human.VisibilityMultiplier = 0.5f;
            _human.Position = Vector3.UnitZ * 15f;
            _mind.Tick(Here, 2f);
            Assert.IsTrue(_mind.IsUnaware);
            _human.Position = Vector3.UnitZ * 10f;
            _mind.Tick(Here, 2f);
            Assert.AreEqual(0.5f, _mind.Suspicion);
            _mind.Tick(Here, 2f);
            Assert.IsTrue(_mind.IsChasing);
        }

        [Test]
        public void NearbyPreyBehind_IsDetectedUnlessObstructed()
        {
            _human.Position = -Vector3.UnitZ;
            _line.IsBlocked = true;
            _mind.Tick(Here, 1f);
            Assert.IsTrue(_mind.IsUnaware);
            _line.IsBlocked = false;
            _mind.Tick(Here, 0.1f);
            Assert.IsTrue(_mind.IsChasing);
        }

        [Test]
        public void OrdinaryNoiseBehindAWallOrShutDoor_IsNotHeardAtAll()
        {
            _line.IsBlocked = true;
            _mind.Hear(Here, _human.Position, 40f);
            Assert.IsTrue(_mind.IsUnaware);
            _line.IsBlocked = false;
            _mind.Hear(Here, _human.Position, 40f);
            Assert.IsTrue(_mind.IsSearching);
        }

        [Test]
        public void GunshotThroughWalls_IsMuffledAndCannotGiveAnAttackTarget()
        {
            _line.IsBlocked = true;
            _mind.HearLoud(Here, _human.Position, 9f);
            Assert.IsTrue(_mind.IsUnaware);
            _mind.HearLoud(Here, _human.Position, 10f);
            Assert.IsTrue(_mind.IsSearching);
            Assert.AreEqual(0.25f, _mind.Suspicion);
            Assert.AreEqual(_human.Position, _mind.SearchPoint);
            Assert.IsFalse(_mind.Allows(Here, _human));
        }

        [Test]
        public void FootstepsBehind_LeadToInvestigationUntilQuiet()
        {
            _human.Position = -Vector3.UnitX * 5f;
            _human.NoiseRadiusMetres = 6f;
            _mind.Tick(Here, 1f);
            Assert.IsTrue(_mind.IsSearching);
            Assert.AreEqual(_human.Position, _mind.SearchPoint);
            _human.NoiseRadiusMetres = 0f;
            _mind.Tick(Here, 10f);
            Assert.IsTrue(_mind.IsUnaware);
        }

        [Test]
        public void Diversion_DoesNotOverrideConfirmedSight()
        {
            _mind.Tick(Here, 2f);
            _mind.Hear(Here, -Vector3.UnitZ, 20f);
            Assert.AreEqual(_human.Position, _mind.SearchPoint);
        }

        [Test]
        public void Outline_MatchesRangeFacingObstaclesAndAlertMemory()
        {
            MutantSenses senses = _mind.Senses;
            senses.Face(Vector3.UnitX);
            Assert.AreEqual(12.5f, senses.SightEnd(Here, 0f, 0.5f).X);
            Assert.AreEqual(-1f, senses.SightEnd(Here, 180f, 1f).X, 0.001f);
            senses.Provoke();
            Assert.AreEqual(-25f, senses.SightEnd(Here, 180f, 1f).X, 0.001f);
            _line.IsBlocked = true;
            Assert.AreEqual(Here, senses.SightEnd(Here, 0f, 1f));
        }

        [Test]
        public void Settings_RejectInvalidDurationsAndFractions()
        {
            var settings = new MutantSettings();
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithDetection(1f, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithHearing(1f, 1.1f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithHearing(1f, 0.5f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithHousePatrol(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithKnockOutDuration(float.NaN));
        }

        [Test]
        public void KeepSearchingHoldsTheSearchOnAPointPastItsOwnNoise()
        {
            _mind.Hear(Here, 3f * Vector3.UnitX, 10f);
            Vector3 goal = 8f * Vector3.UnitZ;
            _line.IsBlocked = true;
            _mind.KeepSearching(goal);
            _mind.HearLoud(Here, Vector3.UnitX, 10f);
            _mind.KeepSearching(goal);
            _mind.Tick(Here, 9f);
            _mind.KeepSearching(goal);
            _mind.Tick(Here, 9f);
            Assert.IsTrue(_mind.IsSearching);
            Assert.AreEqual(goal, _mind.SearchPoint);
        }
    }
}
