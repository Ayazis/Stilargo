using System;
using NUnit.Framework;
using Stilargo.Core.Injuries;

namespace Stilargo.Tests.EditMode.Injuries
{
    public sealed class InjurySettingsTests
    {
        [TestCase(0.4f, 0.75f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(0.75f, 0f)]
        [TestCase(1.5f, 0.4f)]
        public void WithThresholds_Invalid_Throws(float lightlyInjuredBelow, float injuredBelow)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InjurySettings().WithThresholds(lightlyInjuredBelow, injuredBelow));
        }

        [TestCase(0f, 0.25f)]
        [TestCase(float.PositiveInfinity, 0.25f)]
        [TestCase(30f, 0f)]
        [TestCase(30f, 1.5f)]
        public void WithDowned_Invalid_Throws(float bleedOutSeconds, float rescuedFraction)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InjurySettings().WithDowned(bleedOutSeconds, rescuedFraction));
        }

        [TestCase(0f, 0.7f, 1f)]
        [TestCase(0.85f, 1.2f, 1f)]
        [TestCase(0.85f, 0.7f, -1f)]
        public void WithPenalties_Invalid_Throws(float arm, float leg, float healing)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InjurySettings().WithPenalties(arm, leg, healing));
        }

        [Test]
        public void WithFirstAidBleeding_MinimumAboveBase_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InjurySettings().WithFirstAidBleeding(0.3f, 0.03f, 0.4f));
        }

        [TestCase(0f, 2f, 4f)]
        [TestCase(2f, -1f, 4f)]
        [TestCase(2f, 2f, float.NaN)]
        public void WithRanges_Invalid_Throws(float firstAid, float pickUp, float rescue)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InjurySettings().WithRanges(firstAid, pickUp, rescue));
        }

        [TestCase(0f)]
        [TestCase(1.1f)]
        public void WithCarrierMoveSpeed_Invalid_Throws(float multiplier)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InjurySettings().WithCarrierMoveSpeed(multiplier));
        }

        [Test]
        public void Defaults_AreValid()
        {
            var defaults = new InjurySettings();

            Assert.DoesNotThrow(() => new InjurySettings()
                .WithThresholds(defaults.LightlyInjuredBelowHealthFraction, defaults.InjuredBelowHealthFraction)
                .WithDowned(defaults.BleedOutSeconds, defaults.RescuedHealthFraction)
                .WithFirstAidBleeding(defaults.FirstAidBleedMultiplier, defaults.FirstAidBleedReductionPerMedicalLevel, defaults.MinFirstAidBleedMultiplier));
        }
    }
}
