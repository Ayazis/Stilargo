using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorSlammingTests
    {
        private Door _front;
        private FakeSelectable _unit;
        private DoorSlamming _slamming;
        private List<float> _noises;
        private bool _isDoorwayOccupied;

        [SetUp]
        public void SetUp()
        {
            _isDoorwayOccupied = false;
            var settings = new DoorSettings().WithUse(1.5f, 3f, 0.5f).WithSlam(0.2f, 8f);
            HouseDoors doors = DoorTestKit.Doors(settings);
            _front = DoorTestKit.Front(doors);
            _front.TryOpen();
            _unit = new FakeSelectable(DoorTestKit.Hall);
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            combat.Carry(new SurvivorGear(new GearSettings()));
            var actions = new DoorActions(doors, new Dictionary<ISelectable, UnitCombat> { { _unit, combat } })
                .WithDoorwayCheck(door => _isDoorwayOccupied);
            _noises = new List<float>();
            actions.NoiseMade += (point, radius) => _noises.Add(radius);
            _slamming = new DoorSlamming(actions, settings);
        }

        [Test]
        public void OneOrderRunsThroughAndSlamsTheDoorOnceThrough()
        {
            _slamming.RunThrough(_unit, _front);
            Vector3 destination = _unit.FakeOrders.MoveTargets[0];
            Assert.Less(destination.Z, 0f, "The soldier ends up in the street.");
            Assert.IsTrue(_unit.Orders.IsJogging);
            _slamming.Tick();
            Assert.AreEqual(DoorState.Open, _front.State);

            _unit.Position = destination;
            _slamming.Tick();
            Assert.AreEqual(DoorState.Closed, _front.State);
            Assert.IsTrue(_front.WasSlammed);
            CollectionAssert.AreEqual(new[] { 8f }, _noises);
        }

        [Test]
        public void TheSlamWaitsForTheDoorwayToClear()
        {
            _slamming.RunThrough(_unit, _front);
            _unit.Position = _unit.FakeOrders.MoveTargets[0];
            _isDoorwayOccupied = true;
            _slamming.Tick();
            Assert.AreEqual(DoorState.Open, _front.State);

            _isDoorwayOccupied = false;
            _slamming.Tick();
            Assert.AreEqual(DoorState.Closed, _front.State);
        }

        [Test]
        public void AnotherOrderCancelsTheSlam()
        {
            _slamming.RunThrough(_unit, _front);
            _unit.Position = _unit.FakeOrders.MoveTargets[0];
            _unit.Orders.MoveTo(new Vector3(1.5f, 0f, -5f));
            _slamming.Tick();
            Assert.AreEqual(DoorState.Open, _front.State);
        }
    }
}
