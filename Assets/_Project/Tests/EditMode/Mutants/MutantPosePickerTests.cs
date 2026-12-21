using NUnit.Framework;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantPosePickerTests
    {
        private readonly MutantPosePicker _picker = new MutantPosePicker();

        [Test]
        public void Pick_Standing_IsIdle()
        {
            Assert.AreEqual(MutantPose.Idle, _picker.Pick(new MutantPoseInput()));
        }

        [TestCase(1f)]
        [TestCase(3f)]
        public void Pick_Moving_WalksAtAnySpeed(float speed)
        {
            var input = new MutantPoseInput { SpeedMetresPerSecond = speed, IsAttacking = true, IsReactingToHit = true };

            Assert.AreEqual(MutantPose.Walk, _picker.Pick(input));
        }

        [Test]
        public void Pick_Down_IsDeathWhateverElseHappens()
        {
            var input = new MutantPoseInput { IsDown = true, SpeedMetresPerSecond = 3f, IsAttacking = true };

            Assert.AreEqual(MutantPose.Death, _picker.Pick(input));
        }

        [Test]
        public void Pick_TakenDown_FallsAsTakenFromBehind()
        {
            var input = new MutantPoseInput { IsDown = true, IsTakenDown = true };

            Assert.AreEqual(MutantPose.Takedown, _picker.Pick(input));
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
    }
}
