using System;
using NUnit.Framework;
using Stilargo.Core.Rival;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalSettingsTests
    {
        [Test]
        public void Defaults_MatchTheConstants()
        {
            var settings = new RivalSettings();

            Assert.AreEqual(RivalSettings.DefaultSquadSize, settings.SquadSize);
            Assert.AreEqual(RivalDecisionSettings.DefaultMinCommitSeconds, settings.Decisions.MinCommitSeconds);
            Assert.AreEqual(RivalScoreSettings.DefaultDefendHouse, settings.Scores.DefendHouse);
            Assert.AreEqual(RivalEconomySettings.DefaultTargetSquadSize, settings.Economy.TargetSquadSize);
            Assert.AreEqual(RivalTacticsSettings.DefaultRetreatBelowHealthFraction, settings.Tactics.RetreatBelowHealthFraction);
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void WithSquadSize_Invalid_Throws(int units)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalSettings().WithSquadSize(units));
        }

        [TestCase(0f)]
        [TestCase(float.NaN)]
        public void WithMoveSpeed_Invalid_Throws(float speed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalSettings().WithMoveSpeed(speed));
        }

        [Test]
        public void WithHillSpread_Zero_IsAllowed()
        {
            Assert.AreEqual(0f, new RivalSettings().WithHillSpread(0f).HillSpreadMetres);
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        public void WithHillSpread_Invalid_Throws(float metres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalSettings().WithHillSpread(metres));
        }

        [Test]
        public void WithReachAndTolerance_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalSettings().WithScavengeReach(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalSettings().WithScavengeRadius(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalSettings().WithArrivalTolerance(-1f));
        }

        [Test]
        public void WithSections_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RivalSettings().WithDecisions(null));
            Assert.Throws<ArgumentNullException>(() => new RivalSettings().WithScores(null));
            Assert.Throws<ArgumentNullException>(() => new RivalSettings().WithEconomy(null));
            Assert.Throws<ArgumentNullException>(() => new RivalSettings().WithTactics(null));
        }

        [Test]
        public void Decisions_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalDecisionSettings().WithTiming(0f, 1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalDecisionSettings().WithTiming(1f, -1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalDecisionSettings().WithAwareness(0f, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalDecisionSettings().WithOdds(1f, float.NaN));
        }

        [Test]
        public void Scores_Negative_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalScoreSettings().WithEconomyScores(-1f, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalScoreSettings().WithHillScores(0f, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalScoreSettings().WithAttackScores(0f, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalScoreSettings().WithDefenceScores(float.NaN, 0f));
        }

        [Test]
        public void Scores_Zero_TurnsAStrategyOff()
        {
            Assert.AreEqual(0f, new RivalScoreSettings().WithAttackScores(0f, 0f).Raid);
        }

        [Test]
        public void Economy_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalEconomySettings().WithGrowth(0, 1, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalEconomySettings().WithGrowth(1, -1, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalEconomySettings().WithSpending(0, 0, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalEconomySettings().WithSpending(10, 0, 1.5f));
        }

        [Test]
        public void Tactics_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalTacticsSettings().WithRetreat(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RivalTacticsSettings().WithCoverSearch(-1f));
        }
    }
}
