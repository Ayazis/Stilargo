using System;
using NUnit.Framework;
using Stilargo.Core.Camera;

namespace Stilargo.Tests.EditMode.Camera
{
    public sealed class TiltDistanceTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void HeightAfterTilt_SamePitch_KeepsTheHeight()
        {
            Assert.AreEqual(20f, TiltDistance.HeightAfterTilt(20f, 60f, 60f), Tolerance);
        }

        [Test]
        public void HeightAfterTilt_Flatter_LowersTheCamera_KeepingItsDistance()
        {
            float height = TiltDistance.HeightAfterTilt(20f, 90f, 30f);

            Assert.AreEqual(10f, height, Tolerance, "Straight down from 20 m is 20 m away; at 30 degrees that is 10 m up.");
        }

        [Test]
        public void HeightAfterTilt_FromLevel_Fails()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TiltDistance.HeightAfterTilt(10f, 0f, 30f));
        }
    }
}
