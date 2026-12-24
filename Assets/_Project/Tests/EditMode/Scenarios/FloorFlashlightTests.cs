using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Hud;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class FloorFlashlightTests
    {
        private static readonly Vector3 OnTheFloor = new Vector3(5f, 0f, 5f);
        private static readonly Vector3 BesideIt = new Vector3(5.8f, 1f, 5f);
        private static readonly Vector3 AcrossTheRoom = new Vector3(9f, 1f, 5f);

        private FloorFlashlight _flashlight;
        private FakeSelectable _unit;
        private UnitCombat _combat;
        private FlashlightInteraction _interaction;
        private bool _isVisible;

        [SetUp]
        public void SetUp()
        {
            _flashlight = new FloorFlashlight(OnTheFloor);
            _unit = new FakeSelectable(BesideIt);
            _combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            _combat.Carry(new SurvivorGear(new GearSettings()));
            var selection = new UnitSelection();
            selection.Add(new[] { _unit });
            var units = new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } };
            _isVisible = true;
            _interaction = new FlashlightInteraction(_flashlight, selection, units, point => _isVisible);
        }

        [Test]
        public void ClickInReach_PicksItUpOnce()
        {
            int taken = 0;
            HandAction? gesture = null;
            _flashlight.Taken += () => taken++;
            _combat.HandsUsed += (action, point) => gesture = action;

            _interaction.Click();
            _interaction.Click();

            Assert.IsTrue(_combat.Gear.HasFlashlight);
            Assert.IsTrue(_flashlight.IsTaken);
            Assert.AreEqual(1, taken);
            Assert.AreEqual(HandAction.PickUp, gesture);
            Assert.IsFalse(_interaction.IsAvailable);
        }

        [Test]
        public void ClickOutOfReach_WalksThere()
        {
            _unit.Position = AcrossTheRoom;

            _interaction.Click();

            Assert.IsFalse(_flashlight.IsTaken);
            CollectionAssert.AreEqual(new[] { OnTheFloor }, _unit.FakeOrders.MoveTargets);
        }

        [Test]
        public void OutOfSight_ThereIsNothingToPointAt()
        {
            _isVisible = false;

            Assert.IsFalse(_interaction.IsAvailable);
            Assert.IsFalse(_interaction.CanClick);
        }

        [Test]
        public void SoldierWithAFlashlight_LeavesItLying()
        {
            _combat.Gear.TakeFlashlight();

            Assert.IsFalse(_interaction.IsAvailable);
            Assert.Throws<InvalidOperationException>(() => _flashlight.GiveTo(_combat));
        }

        [Test]
        public void AStoreyUp_IsOutOfReach()
        {
            Assert.IsTrue(_flashlight.InReach(BesideIt));
            Assert.IsFalse(_flashlight.InReach(BesideIt + (Vector3.UnitY * 3.5f)));
        }
    }
}
