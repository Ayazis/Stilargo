using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Rival;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalWoundedRetreatTests
    {
        private const float BadlyHurt = 0.1f;

        private static readonly IReadOnlyList<ICombatTarget> Nobody = Array.Empty<ICombatTarget>();

        private RivalTestWorld _test;
        private RivalWoundedRetreat _retreat;
        private FakeRivalUnit _hurt;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _retreat = new RivalWoundedRetreat();
            _hurt = _test.Units[0];
            _hurt.HealthFraction = BadlyHurt;
        }

        [Test]
        public void Tick_WhileTheHillIsFarFromDecided_KeepsTheWoundedHome()
        {
            _retreat.Tick(_test.World);

            Assert.IsTrue(_test.Squad.IsWithdrawn(_hurt));
            Assert.AreEqual(1, _test.Squad.WithdrawnCount);
        }

        [Test]
        public void Tick_OnceTheEnemyIsCloseToWinningByTheHill_TheWoundedRejoin()
        {
            _retreat.Tick(_test.World);
            HoldHillForPlayer(_test.Settings.Tactics.LastStandHillProgress);

            _retreat.Tick(_test.World);

            Assert.IsFalse(_test.Squad.IsWithdrawn(_hurt));
            Assert.IsTrue(_test.Squad.IsAvailable(_hurt));
        }

        [Test]
        public void Tick_DuringALastStand_WithdrawsNobody()
        {
            HoldHillForPlayer(_test.Settings.Tactics.LastStandHillProgress);

            _retreat.Tick(_test.World);

            Assert.AreEqual(0, _test.Squad.WithdrawnCount);
        }

        [Test]
        public void Tick_OnceAWithdrawnUnitHasHealed_ItRejoins()
        {
            _retreat.Tick(_test.World);
            _hurt.HealthFraction = _test.Settings.Tactics.RejoinAboveHealthFraction;

            _retreat.Tick(_test.World);

            Assert.IsTrue(_test.Squad.IsAvailable(_hurt));
        }

        [Test]
        public void Tick_WhileAWithdrawnUnitIsStillHealing_ItStaysHome()
        {
            _retreat.Tick(_test.World);
            _hurt.HealthFraction = _test.Settings.Tactics.RejoinAboveHealthFraction - 0.1f;

            _retreat.Tick(_test.World);

            Assert.IsTrue(_test.Squad.IsWithdrawn(_hurt));
        }

        [Test]
        public void Rejoin_OfAUnitThatIsNotWithdrawn_Throws()
        {
            Assert.Throws<ArgumentException>(() => _test.Squad.Rejoin(_test.Units[1]));
        }

        private void HoldHillForPlayer(float share)
        {
            float seconds = _test.Hill.Settings.HoldDurationSeconds * share;
            _test.Hill.Tick(seconds, new ICombatTarget[] { new FakeCombatTarget(RivalTestWorld.HillCenter, 1f) }, Nobody);
        }
    }
}
