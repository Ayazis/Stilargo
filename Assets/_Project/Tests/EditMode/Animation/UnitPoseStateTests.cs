using NUnit.Framework;
using Stilargo.Core.Animation;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class UnitPoseStateTests
    {
        [TestCase(UnitPose.Idle, "Idle")]
        [TestCase(UnitPose.Run, "Run")]
        [TestCase(UnitPose.Aim, "Aim")]
        [TestCase(UnitPose.Crouch, "Crouch")]
        public void NameFor_Armed_IsThePose(UnitPose pose, string state)
        {
            Assert.AreEqual(state, UnitPoseState.NameFor(pose, true));
        }

        [TestCase(UnitPose.Idle, UnitPoseState.UnarmedIdle)]
        [TestCase(UnitPose.Run, "Run")]
        [TestCase(UnitPose.Aim, UnitPoseState.UnarmedIdle)]
        [TestCase(UnitPose.Crouch, UnitPoseState.UnarmedCrouch)]
        public void NameFor_Unarmed_HoldsNoRifle(UnitPose pose, string state)
        {
            Assert.AreEqual(state, UnitPoseState.NameFor(pose, false));
        }
    }
}
