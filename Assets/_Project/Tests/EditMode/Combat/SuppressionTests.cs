using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class SuppressionTests
    {
        private const float Tolerance = 0.0001f;
        private static readonly Vector3 Shooter = new Vector3(10f, 0f, 0f);

        private Suppression _suppression;

        [SetUp]
        public void SetUp()
        {
            SuppressionSettings settings = new SuppressionSettings()
                .WithBuildUp(0.1f, 0.2f, 0.1f)
                .WithEffects(0.3f, 0.5f, 0.3f);
            _suppression = new Suppression(settings);
        }

        [Test]
        public void New_IsCalmWithoutPenalties()
        {
            Assert.IsFalse(_suppression.IsSuppressed);
            Assert.IsFalse(_suppression.HasThreat);
            Assert.AreEqual(1f, _suppression.HitChanceMultiplier, Tolerance);
            Assert.AreEqual(1f, _suppression.MoveSpeedMultiplier, Tolerance);
        }

        [Test]
        public void ShotsRaiseTheLevel_HitsMoreThanMisses()
        {
            _suppression.TakeNearMiss(Shooter);
            _suppression.TakeHit(Shooter);

            Assert.AreEqual(0.3f, _suppression.Level, Tolerance);
            Assert.IsTrue(_suppression.IsSuppressed);
        }

        [Test]
        public void Shot_RemembersWhereItCameFrom()
        {
            _suppression.TakeNearMiss(Shooter);

            Assert.IsTrue(_suppression.HasThreat);
            Assert.AreEqual(Shooter, _suppression.ThreatPosition);
        }

        [Test]
        public void Level_IsCappedAtOne()
        {
            for (int shot = 0; shot < 10; shot++)
            {
                _suppression.TakeHit(Shooter);
            }

            Assert.AreEqual(1f, _suppression.Level, Tolerance);
            Assert.AreEqual(0.5f, _suppression.HitChanceMultiplier, Tolerance);
            Assert.AreEqual(0.7f, _suppression.MoveSpeedMultiplier, Tolerance);
        }

        [Test]
        public void Tick_FadesAndForgetsTheThreatAtZero()
        {
            _suppression.TakeHit(Shooter);

            _suppression.Tick(1f);
            Assert.AreEqual(0.1f, _suppression.Level, Tolerance);
            Assert.IsTrue(_suppression.HasThreat);

            _suppression.Tick(5f);
            Assert.AreEqual(0f, _suppression.Level, Tolerance);
            Assert.IsFalse(_suppression.HasThreat);
        }

        [Test]
        public void Settings_MoveSpeedPenaltyOfOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SuppressionSettings().WithEffects(0.3f, 0.5f, 1f));
        }

        [Test]
        public void Settings_MinSearchAboveBase_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SuppressionSettings().WithCoverSearchTime(1f, 0.1f, 2f));
        }

        [TestCase(0f)]
        [TestCase(181f)]
        public void Settings_FlankAngleOutOfRange_Throws(float degrees)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SuppressionSettings().WithFlankAngle(degrees));
        }

        [TestCase(-0.1f, 0.2f, 0.1f)]
        [TestCase(0.1f, 1.5f, 0.1f)]
        [TestCase(0.1f, 0.2f, -1f)]
        public void Settings_InvalidBuildUp_Throws(float perMiss, float perHit, float decay)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SuppressionSettings().WithBuildUp(perMiss, perHit, decay));
        }
    }
}
