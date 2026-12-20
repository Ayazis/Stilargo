using System;
using NUnit.Framework;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class WorldLabelScaleTests
    {
        [Test]
        public void FullSizeAtReferenceDistanceAndShrinksFartherAway()
        {
            var scale = new WorldLabelScale(10f, 0.25f, 2f);

            Assert.AreEqual(1f, scale.At(10f), 1e-5f);
            Assert.AreEqual(0.5f, scale.At(20f), 1e-5f);
            Assert.AreEqual(2f, scale.At(5f), 1e-5f);
        }

        [Test]
        public void StaysWithinLimits()
        {
            var scale = new WorldLabelScale(10f, 0.25f, 2f);

            Assert.AreEqual(0.25f, scale.At(1000f), 1e-5f);
            Assert.AreEqual(2f, scale.At(0.1f), 1e-5f);
            Assert.AreEqual(2f, scale.At(0f), 1e-5f);
        }

        [Test]
        public void RejectsInvalidLimits()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldLabelScale(0f, 0.5f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldLabelScale(10f, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldLabelScale(10f, 2f, 1f));
        }
    }
}
