using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Hill;
using Stilargo.Core.Rival;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class HillStandingTests
    {
        private const float Tolerance = 0.0001f;

        private static readonly IReadOnlyList<ICombatTarget> Nobody = Array.Empty<ICombatTarget>();

        private RivalTestWorld _test;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
        }

        [Test]
        public void RivalsOwnHold_CountsOnlyOnceItCanWin()
        {
            HillStanding rival = HillStanding.ForRival(_test.Hill);
            _test.Hill.Tick(HalfHold(), Nobody, OnHill());
            Assert.AreEqual(0f, rival.OwnProgress, Tolerance);

            _test.Hill.CountRivalHold();

            Assert.AreEqual(0.5f, rival.OwnProgress, Tolerance);
            Assert.IsTrue(rival.IsHolding);
        }

        [Test]
        public void PlayerSide_SeesTheHillTheOtherWayRound()
        {
            _test.Hill.CountRivalHold();
            _test.Hill.Tick(HalfHold(), Nobody, OnHill());
            HillStanding player = HillStanding.ForPlayer(_test.Hill);

            Assert.AreEqual(0.5f, player.EnemyProgress, Tolerance);
            Assert.AreEqual(0f, player.OwnProgress, Tolerance);
            Assert.IsTrue(player.IsEnemyThere);
            Assert.IsFalse(player.IsHolding);
        }

        [Test]
        public void ContestHill_WhileHoldingItAlone_IsWantedMore()
        {
            var strategy = new ContestHillStrategy();
            float before = strategy.Score(_test.World);

            _test.Hill.Tick(0f, Nobody, OnHill());

            Assert.AreEqual(before + _test.Settings.Scores.ContestHillHolding, strategy.Score(_test.World), Tolerance);
        }

        [Test]
        public void ContestHill_GrowsMorePressingAsTheMatchGoesOn()
        {
            var strategy = new ContestHillStrategy();
            float before = strategy.Score(_test.World);

            _test.World.AddTime(600f);

            Assert.AreEqual(before + (10f * _test.Settings.Scores.ContestHillPerMinute), strategy.Score(_test.World), Tolerance);
        }

        private float HalfHold()
        {
            return _test.Hill.Settings.HoldDurationSeconds * 0.5f;
        }

        private static IReadOnlyList<ICombatTarget> OnHill()
        {
            return new ICombatTarget[] { new FakeCombatTarget(RivalTestWorld.HillCenter, 1f) };
        }
    }
}
