using System;
using NUnit.Framework;
using Stilargo.Core.Camera;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Camera
{
    public sealed class CameraLimitsTests
    {
        [Test]
        public void ShippedFile_LetsTheCameraComeDownToNearEyeLevel()
        {
            CameraLimits limits = ConfigFile.Read<CameraConfig>(CameraConfig.FileName).ToLimits();

            Assert.LessOrEqual(limits.MinHeightMetres, 2f);
            Assert.AreEqual(PitchLimits.LowestAllowedDegrees, limits.Tilt.MinDegrees);
        }

        [Test]
        public void WithHeight_MinAboveMax_Fails()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraLimits().WithHeight(10f, 5f));
        }

        [Test]
        public void WithHeight_ZeroMin_Fails()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraLimits().WithHeight(0f, 5f));
        }

        [Test]
        public void WithStartHeight_WithinRange_IsKept()
        {
            Assert.AreEqual(8f, new CameraLimits().WithHeight(2f, 60f).WithStartHeight(8f).StartHeightMetres);
        }

        [Test]
        public void WithStartHeight_OutsideRange_Fails()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraLimits().WithHeight(2f, 60f).WithStartHeight(1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraLimits().WithHeight(2f, 60f).WithStartHeight(61f));
        }

        [Test]
        public void WithTilt_BelowTheLowestAllowed_Fails()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraLimits().WithTilt(5f, 85f));
        }
    }
}
