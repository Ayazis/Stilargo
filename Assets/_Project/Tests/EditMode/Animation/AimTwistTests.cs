using NUnit.Framework;
using Stilargo.Core.Animation;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class AimTwistTests
    {
        private const float MaxYaw = 60f;
        private const float MaxPitch = 30f;
        private const float Tolerance = 0.001f;

        private static readonly AimTwistLimits Limits = new AimTwistLimits(MaxYaw, MaxPitch);

        [Test]
        public void Towards_WithinLimits_KeepsAngles()
        {
            AimTwist twist = AimTwist.Towards(20f, -10f, Limits);
            Assert.That(twist.YawDegrees, Is.EqualTo(20f).Within(Tolerance));
            Assert.That(twist.PitchDegrees, Is.EqualTo(-10f).Within(Tolerance));
        }

        [Test]
        public void Towards_BeyondLimits_Clamps()
        {
            AimTwist twist = AimTwist.Towards(-120f, 50f, Limits);
            Assert.That(twist.YawDegrees, Is.EqualTo(-MaxYaw).Within(Tolerance));
            Assert.That(twist.PitchDegrees, Is.EqualTo(MaxPitch).Within(Tolerance));
        }

        [Test]
        public void Towards_AngleAboveHalfTurn_WrapsToShortestWay()
        {
            AimTwist twist = AimTwist.Towards(340f, 0f, Limits);
            Assert.That(twist.YawDegrees, Is.EqualTo(-20f).Within(Tolerance));
        }
    }
}
