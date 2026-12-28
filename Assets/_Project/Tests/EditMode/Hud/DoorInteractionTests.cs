using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Interiors.Doors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class DoorInteractionTests
    {
        private Door _front;
        private Door _inside;
        private FakeSelectable _unit;
        private FakeSelectable _other;
        private SurvivorGear _gear;
        private SurvivorGear _otherGear;
        private UnitSelection _selection;
        private DoorMenu _menu;
        private DoorInteraction _interaction;

        [SetUp]
        public void SetUp()
        {
            var settings = new DoorSettings().WithBarricading(2, 8f, 4f).WithUse(1.5f, 3f, 0.5f);
            HouseDoors doors = DoorTestKit.Doors(settings);
            _front = DoorTestKit.Front(doors);
            _inside = DoorTestKit.Inside(doors);
            _unit = new FakeSelectable(DoorTestKit.Hall);
            _gear = new SurvivorGear(new GearSettings());
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            combat.Carry(_gear);
            _selection = new UnitSelection();
            _selection.Add(new[] { _unit });
            _other = new FakeSelectable(DoorTestKit.Hall + (Vector3.UnitZ * 3f));
            var otherCombat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            _otherGear = new SurvivorGear(new GearSettings());
            otherCombat.Carry(_otherGear);
            var actions = new DoorActions(doors, new Dictionary<ISelectable, UnitCombat> { { _unit, combat }, { _other, otherCombat } });
            _menu = new DoorMenu(_selection, doors, actions);
            _interaction = new DoorInteraction(_menu, _front);
        }

        [Test]
        public void ALeftClickOpensTheDoorInReach()
        {
            StringAssert.Contains("Open door", _interaction.ClickText);
            Assert.AreEqual(3f, _interaction.NoiseMetres);
            _interaction.Click();
            Assert.IsFalse(_front.IsShut);
            StringAssert.Contains("Close door", _interaction.ClickText);
        }

        [Test]
        public void WithASquadTheNearestSoldierOpensTheDoor()
        {
            _selection.Replace(new[] { _other, _unit });
            _interaction.Click();
            Assert.IsFalse(_front.IsShut);
            Assert.IsEmpty(_other.FakeOrders.MoveTargets);
        }

        [Test]
        public void WithASquadWhoeverHasThePlanksBarricades()
        {
            _otherGear.TryPack(PackItem.Plank);
            _otherGear.TryPack(PackItem.Plank);
            _selection.Replace(new[] { _unit, _other });
            Assert.IsTrue(_interaction.TryRightClick());
            Assert.AreEqual(1, _other.FakeOrders.MoveTargets.Count);
            Assert.IsEmpty(_unit.FakeOrders.MoveTargets);
        }

        [Test]
        public void OutOfReachALeftClickOnlyWalksThere()
        {
            _unit.Position = DoorTestKit.Hall + (Vector3.UnitZ * 3f);
            StringAssert.DoesNotContain("Walk to", _interaction.ClickText);
            _interaction.Click();
            Assert.IsTrue(_front.IsShut);
            Assert.AreEqual(1, _unit.FakeOrders.MoveTargets.Count());
        }

        [Test]
        public void ARightClickWithoutPlanksStaysAMoveOrder()
        {
            StringAssert.Contains("planks", _interaction.DetailText);
            Assert.IsFalse(_interaction.CanRightClick);
            Assert.IsFalse(_interaction.TryRightClick());
        }

        [Test]
        public void ARightClickWithPlanksBarricadesAndASecondOneDoesNotCancelIt()
        {
            _gear.TryPack(PackItem.Plank);
            _gear.TryPack(PackItem.Plank);
            Assert.IsTrue(_interaction.TryRightClick());
            Assert.IsTrue(_menu.IsWorkingOn(_front));
            Assert.IsTrue(_interaction.TryRightClick());
            Assert.IsFalse(_interaction.CanClick);
        }

        [Test]
        public void AnInsideDoorHasNothingToBarricade()
        {
            var inside = new DoorInteraction(_menu, _inside);
            Assert.IsEmpty(inside.DetailText);
            Assert.IsFalse(inside.TryRightClick());
        }

        [Test]
        public void NothingIsOfferedWithoutASelectedSoldierOrForABrokenDoor()
        {
            Assert.IsTrue(_interaction.IsAvailable);
            _front.Bash(1000f);
            Assert.IsFalse(_interaction.IsAvailable);

            var inside = new DoorInteraction(_menu, _inside);
            Assert.IsTrue(inside.IsAvailable);
            _selection.Remove(_unit);
            Assert.IsFalse(inside.IsAvailable);
        }
    }
}
