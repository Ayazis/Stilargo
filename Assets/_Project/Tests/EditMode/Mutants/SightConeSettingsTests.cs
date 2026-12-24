using System;
using NUnit.Framework;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class SightConeSettingsTests
    {
        [Test]
        public void WithShowDistance_RejectsZero()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SightConeSettings().WithShowDistance(0f));
        }

        [Test]
        public void WithTracing_RejectsTooFewRays()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SightConeSettings().WithTracing(2, 0.1f));
        }

        [Test]
        public void WithTracing_RejectsANegativeInterval()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SightConeSettings().WithTracing(64, -0.1f));
        }

        [Test]
        public void WithLook_RejectsAnOpacityAboveOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SightConeSettings().WithLook(1.5f, 0.5f));
        }
    }
}
