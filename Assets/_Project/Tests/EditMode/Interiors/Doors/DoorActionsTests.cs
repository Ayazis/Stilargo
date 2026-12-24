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
    public sealed class DoorActionsTests
    {
        private HouseDoors _doors;
        private Door _front;
        private FakeSelectable _unit;
        private SurvivorGear _gear;
        private DoorActions _actions;
        private List<float> _noises;
        private bool _isDoorwayOccupied;

        [SetUp]
        public void SetUp()
        {
            _isDoorwayOccupied = false;
            var settings = new DoorSettings().WithBarricading(2, 8f, 4f).WithUse(1.5f, 3f, 0.5f).WithBarricadeNoise(12f);
            _doors = DoorTestKit.Doors(settings);
            _front = DoorTestKit.Front(_doors);
            _unit = new FakeSelectable(DoorTestKit.Hall);
            _gear = new SurvivorGear(new GearSettings());
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            combat.Carry(_gear);
            _actions = new DoorActions(_doors, new Dictionary<ISelectable, UnitCombat> { { _unit, combat } })
                .WithDoorwayCheck(door => _isDoorwayOccupied);
            _noises = new List<float>();
            _actions.NoiseMade += (point, radius) => _noises.Add(radius);
        }

        private void PackPlanks(int count)
        {
            for (int plank = 0; plank < count; plank++)
            {
                _gear.TryPack(PackItem.Plank);
            }
        }

        [Test]
        public void AnOpenDoorIsClosedFromWhereTheSoldierStandsAtAnyAngle()
        {
            _front.TryOpen();
            Vector3 beside = _front.Spot.Centre + new Vector3(2f, 0f, 1f);
            _unit.Position = beside;

            _actions.Use(_unit, _front);

            Assert.AreEqual(DoorState.Closed, _front.State);
            Assert.IsEmpty(_unit.FakeOrders.MoveTargets);
        }

        [Test]
        public void ASoldierOutOfReachWalksToTheDoorOnItsOwnSideFirst()
        {
            _unit.Position = new Vector3(1.5f, 0f, 5f);
            _actions.Use(_unit, _front);
            Assert.AreEqual(DoorState.Closed, _front.State);
            Assert.AreEqual(1, _unit.FakeOrders.MoveTargets.Count);
            Assert.Greater(_unit.FakeOrders.MoveTargets[0].Z, 0f, "The soldier stays inside the house.");
            Assert.LessOrEqual(_front.Spot.GroundDistanceTo(_unit.FakeOrders.MoveTargets[0]), 1.5f);
            Assert.IsEmpty(_noises);
        }

        [Test]
        public void ALockedDoorIsForcedInTimeWithALotOfNoiseAndStaysBroken()
        {
            _front.Lock();
            _unit.Position = _front.Spot.Centre;
            Assert.IsFalse(_front.CanOpen);

            _actions.Use(_unit, _front);
            Assert.IsTrue(_front.IsLocked);
            _actions.Tick(_doors.Settings.ForceLockSeconds);

            Assert.IsFalse(_front.IsLocked);
            Assert.AreEqual(DoorState.Broken, _front.State);
            CollectionAssert.AreEqual(new[] { 12f, _doors.Settings.ForceLockNoiseMetres }, _noises);
        }

        [Test]
        public void ASoldierTooWeakToForceItNeedsTheKey()
        {
            _actions.WithForcingBy(unit => false);
            _front.Lock();
            _unit.Position = _front.Spot.Centre;
            Assert.IsFalse(_actions.CanUse(_unit, _front));

            _front.Unlock();
            _actions.Use(_unit, _front);
            Assert.AreEqual(DoorState.Open, _front.State);
        }

        [Test]
        public void ASoldierSentToCloseADoorClosesItOnArrival()
        {
            _front.TryOpen();
            _unit.Position = new Vector3(1.5f, 0f, 5f);
            _actions.Use(_unit, _front);
            _actions.Tick(1f);
            Assert.AreEqual(DoorState.Open, _front.State, "Still on the way.");

            ArriveAtTheDoor();

            Assert.AreEqual(DoorState.Closed, _front.State);
            CollectionAssert.AreEqual(new[] { 3f }, _noises);
        }

        [Test]
        public void ASoldierSentToOpenADoorOpensItOnArrival()
        {
            _unit.Position = new Vector3(1.5f, 0f, 5f);
            _actions.Use(_unit, _front);

            ArriveAtTheDoor();

            Assert.AreEqual(DoorState.Open, _front.State);
        }

        [Test]
        public void AnotherOrderOnTheWayForgetsTheDoor()
        {
            _unit.Position = new Vector3(1.5f, 0f, 5f);
            _actions.Use(_unit, _front);
            _unit.Orders.MoveTo(new Vector3(3f, 0f, 3f));

            ArriveAtTheDoor();

            Assert.AreEqual(DoorState.Closed, _front.State);
        }

        [Test]
        public void ASoldierWaitsForTheDoorwayToClearBeforeClosing()
        {
            _front.TryOpen();
            _unit.Position = new Vector3(1.5f, 0f, 5f);
            _actions.Use(_unit, _front);
            _isDoorwayOccupied = true;
            ArriveAtTheDoor();
            Assert.AreEqual(DoorState.Open, _front.State);

            _isDoorwayOccupied = false;
            _actions.Tick(1f);

            Assert.AreEqual(DoorState.Closed, _front.State);
        }

        private void ArriveAtTheDoor()
        {
            _unit.Position = DoorTestKit.Hall;
            _unit.FakeOrders.Arrive();
            _actions.Tick(0.1f);
        }

        [Test]
        public void InReachTheDoorOpensAndClosesWithASmallNoise()
        {
            _actions.Use(_unit, _front);
            Assert.AreEqual(DoorState.Open, _front.State);
            _actions.Use(_unit, _front);
            Assert.AreEqual(DoorState.Closed, _front.State);
            CollectionAssert.AreEqual(new[] { 3f, 3f }, _noises);
        }

        [Test]
        public void ADoorDoesNotShutOnSomeoneInTheDoorway()
        {
            _front.TryOpen();
            _isDoorwayOccupied = true;
            Assert.IsFalse(_actions.CanUse(_unit, _front));
            _actions.Use(_unit, _front);
            Assert.AreEqual(DoorState.Open, _front.State);
        }

        [Test]
        public void BarricadingTakesPlanksAndTime()
        {
            PackPlanks(1);
            Assert.IsFalse(_actions.CanBarricade(_unit, _front), "One plank is too few.");
            PackPlanks(1);
            _actions.Barricade(_unit, _front);
            Assert.IsNotNull(_actions.WorkOf(_unit));
            Assert.IsFalse(_actions.CanUse(_unit, _front), "One job at a time.");
            _actions.Tick(7f);
            Assert.IsFalse(_front.IsBarricaded);
            Assert.AreEqual(2, _gear.Planks);

            _actions.Tick(1f);
            Assert.IsTrue(_front.IsBarricaded);
            Assert.AreEqual(0, _gear.Planks);
            Assert.IsNull(_actions.WorkOf(_unit));
            CollectionAssert.AreEqual(new[] { 12f, 12f }, _noises);
        }

        [Test]
        public void EveryActionWorksFromTheStreetToo()
        {
            _unit.Position = DoorTestKit.Street;
            _actions.Use(_unit, _front);
            Assert.AreEqual(DoorState.Open, _front.State);
            _actions.Use(_unit, _front);
            Assert.AreEqual(DoorState.Closed, _front.State);

            PackPlanks(2);
            _actions.Barricade(_unit, _front);
            _actions.Tick(8f);
            Assert.IsTrue(_front.IsBarricaded);
            _actions.TearDown(_unit, _front);
            _actions.Tick(4f);
            Assert.IsFalse(_front.IsBarricaded);
            Assert.AreEqual(2, _gear.Planks);
        }

        [Test]
        public void AMoveOrderCancelsBarricadingAndKeepsThePlanks()
        {
            PackPlanks(2);
            _actions.Barricade(_unit, _front);
            _actions.Tick(4f);
            _unit.Orders.MoveTo(new Vector3(3f, 0f, 3f));
            _actions.Tick(4f);
            Assert.IsFalse(_front.IsBarricaded);
            Assert.AreEqual(2, _gear.Planks);
            Assert.IsNull(_actions.WorkOf(_unit));
        }

        [Test]
        public void TearingDownReturnsThePlanksToThePack()
        {
            _front.Barricade();
            Assert.IsFalse(_actions.CanUse(_unit, _front), "A barricaded door does not open.");
            _actions.TearDown(_unit, _front);
            _actions.Tick(4f);
            Assert.IsFalse(_front.IsBarricaded);
            Assert.AreEqual(2, _gear.Planks);
            Assert.IsTrue(_actions.CanUse(_unit, _front));
        }
    }
}
