using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Injuries;

namespace Stilargo.Tests.EditMode.Injuries
{
    public sealed class FirstAidRuleTests
    {
        private const float Tolerance = 0.0001f;

        private FirstAidRule _rule;

        [SetUp]
        public void SetUp()
        {
            var settings = new InjurySettings()
                .WithFirstAidBleeding(0.5f, 0.05f, 0.2f)
                .WithRanges(2f, 2f, 4f);
            _rule = new FirstAidRule(settings);
        }

        [Test]
        public void BleedMultiplier_MedicalZero_IsTheBaseRate()
        {
            Assert.AreEqual(0.5f, _rule.BleedMultiplierFor(0), Tolerance);
        }

        [Test]
        public void BleedMultiplier_DropsPerMedicalLevel()
        {
            Assert.AreEqual(0.35f, _rule.BleedMultiplierFor(3), Tolerance);
        }

        [Test]
        public void BleedMultiplier_StopsAtTheMinimum()
        {
            Assert.AreEqual(0.2f, _rule.BleedMultiplierFor(10), Tolerance);
        }

        [Test]
        public void BleedMultiplier_NegativeLevel_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _rule.BleedMultiplierFor(-1));
        }

        [Test]
        public void IsInReach_UsesGroundDistance()
        {
            Assert.IsTrue(_rule.IsInReach(Vector3.Zero, new Vector3(2f, 5f, 0f)));
            Assert.IsFalse(_rule.IsInReach(Vector3.Zero, new Vector3(2.1f, 0f, 0f)));
        }

        [Test]
        public void Unaided_IsFullRate()
        {
            Assert.AreEqual(1f, FirstAidRule.Unaided, Tolerance);
        }
    }
}
