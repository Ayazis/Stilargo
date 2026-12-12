using System;
using NUnit.Framework;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantPosePickerTests
    {
        private const float RunThreshold = 2f;

        private readonly MutantPosePicker _picker = new MutantPosePicker(RunThreshold);

        [Test]
        public void Pick_Standing_IsIdle()
        {
            Assert.AreEqual(MutantPose.Idle, _picker.Pick(new MutantPoseInput()));
        }

        [TestCase(1f, MutantPose.Walk)]
        [TestCase(3f, MutantPose.Run)]
        public void Pick_Moving_WalksOrRunsBySpeed(float speed, MutantPose expected)
        {
            var input = new MutantPoseInput { SpeedMetresPerSecond = speed, IsAttacking = true, IsReactingToHit = true };

            Assert.AreEqual(expected, _picker.Pick(input));
        }

        [Test]
        public void Pick_Down_IsDeathWhateverElseHappens()
        {
            var input = new MutantPoseInput { IsDown = true, SpeedMetresPerSecond = 3f, IsAttacking = true };

            Assert.AreEqual(MutantPose.Death, _picker.Pick(input));
        }

        [Test]
        public void Pick_Standing_HitBeatsTurnBeatsAttack()
        {
            var input = new MutantPoseInput { IsReactingToHit = true, IsTurning = true, IsAttacking = true };
            Assert.AreEqual(MutantPose.Hit, _picker.Pick(input));

            input.IsReactingToHit = false;
            Assert.AreEqual(MutantPose.Turn, _picker.Pick(input));

            input.IsTurning = false;
            Assert.AreEqual(MutantPose.Attack, _picker.Pick(input));
        }

        [Test]
        public void Constructor_RunThresholdNotAboveWalking_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MutantPosePicker(0f));
        }
    }
}
