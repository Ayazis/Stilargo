using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class SoldierActionsTests
    {
        private SurvivorGear _gear;
        private SoldierActions _actions;

        [SetUp]
        public void SetUp()
        {
            _gear = new SurvivorGear(new GearSettings());
            _actions = new SoldierActions(_gear);
        }

        [TestCase(HandAction.Punch, SoldierActions.Punch)]
        [TestCase(HandAction.Slash, SoldierActions.Slash)]
        [TestCase(HandAction.Throw, SoldierActions.Reach)]
        [TestCase(HandAction.Force, SoldierActions.Force)]
        [TestCase(HandAction.Bandage, SoldierActions.Treat)]
        [TestCase(HandAction.Reach, SoldierActions.Reach)]
        [TestCase(HandAction.PickUp, SoldierActions.PickUp)]
        public void GestureTemporarilyReplacesTheCarriedWeapon(HandAction action, string state)
        {
            _gear.TakeRifle();
            _actions.Begin(action, Vector3.UnitZ);
            _actions.Tick(0.2f);
            Assert.AreEqual(Vector3.UnitZ, _actions.Target);
            Assert.AreEqual(state, _actions.UpperBody(UnitPose.Run, 2f));
            Assert.IsFalse(_actions.ShowsGun);
            Assert.AreEqual(action == HandAction.Slash, _actions.ShowsKnife);
            Assert.AreEqual(action == HandAction.Bandage, _actions.ShowsBandage);
            Assert.That(_actions.Progress, Is.InRange(0.1f, 0.5f));
            _actions.Tick(2f);
            Assert.AreEqual(SoldierActions.Rifle, _actions.UpperBody(UnitPose.Run, 2f));
            Assert.IsTrue(_actions.ShowsGun);
            Assert.IsFalse(_actions.ShowsKnife);
        }

        [Test]
        public void TakedownShowsTheKnifeAndLeavesTheUpperBodyToTheFullBodyClip()
        {
            _gear.TakeKnife();
            _actions.Begin(HandAction.Takedown, Vector3.UnitZ);

            Assert.IsTrue(_actions.ShowsKnife);
            Assert.IsNull(_actions.UpperBody(UnitPose.Crouch, 3f));
        }

        [Test]
        public void SwitchingWeaponsEndsTheGestureAndDrawsTheCorrectModel()
        {
            _gear.TakeKnife();
            Assert.IsTrue(_actions.ShowsKnife);
            _actions.Begin(HandAction.Throw, Vector3.UnitX);
            _gear.TakePistol();
            _actions.Tick(0f);
            Assert.IsFalse(_actions.IsBusy);
            Assert.IsFalse(_actions.ShowsKnife);
            Assert.AreEqual(SoldierActions.PistolIdle, _actions.UpperBody(UnitPose.Idle, 3f));
            Assert.AreEqual(SoldierActions.PistolFire, _actions.UpperBody(UnitPose.Run, 0f));
            Assert.AreEqual(SoldierActions.PistolAim, _actions.UpperBody(UnitPose.Aim, 1f));
            _gear.Equip(Equipment.Melee);
            Assert.IsNull(_actions.UpperBody(UnitPose.Idle, 0f));
        }

        [Test]
        public void ARepeatedActionRestartsOnTheNewTarget()
        {
            _actions.Begin(HandAction.Reach, Vector3.UnitX);
            _actions.Tick(0.4f);
            _actions.Begin(HandAction.Reach, Vector3.UnitZ);
            Assert.AreEqual(0f, _actions.Progress);
            Assert.AreEqual(Vector3.UnitZ, _actions.Target);
        }
    }
}
