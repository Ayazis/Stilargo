using System;
using NUnit.Framework;
using Stilargo.Core.Sound;

namespace Stilargo.Tests.EditMode.Sound
{
    public sealed class NoiseSettingsTests
    {
        [Test]
        public void WithHearingRadius_Zero_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NoiseSettings().WithHearingRadius(0f));
        }

        [Test]
        public void WithErrorFraction_AboveOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NoiseSettings().WithErrorFraction(1.5f));
        }

        [Test]
        public void WithPulseDuration_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NoiseSettings().WithPulseDuration(float.NaN));
        }

        [Test]
        public void WithMergeRadius_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NoiseSettings().WithMergeRadius(-1f));
        }
    }
}
