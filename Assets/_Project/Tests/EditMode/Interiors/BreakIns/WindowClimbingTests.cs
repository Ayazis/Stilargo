using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Interiors.Doors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    public sealed class WindowClimbingTests
    {
        private static readonly Vector3 InsideLanding = new Vector3(5.5f, 0f, 1f);
        private static readonly Vector3 OutsideLanding = new Vector3(5.5f, 0f, -1f);

        private HouseWindow _window;
        private FakeWindowPassage _passage;
        private FakeSelectable _unit;
        private WindowClimbing _climbing;
        private bool _isFit;
        private float _noise;

        [SetUp]
        public void SetUp()
        {
            _window = WindowTestKit.Window();
            _passage = new FakeWindowPassage(_window);
            _unit = new FakeSelectable(InsideLanding);
            _isFit = true;
            _noise = 0f;
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            combat.Carry(new SurvivorGear(new GearSettings()));
            var actions = new DoorActions(DoorTestKit.Doors(WindowTestKit.Doors()), new Dictionary<ISelectable, UnitCombat> { { _unit, combat } });
            _climbing = new WindowClimbing(actions, new WindowSettings().WithClimbNoise(4f), window => _passage).WithFitnessCheck(unit => _isFit);
            _climbing.NoiseMade += (point, metres) => _noise = metres;
        }

        [Test]
        public void AtTheWindowTheSoldierGoesStraightThrough()
        {
            _climbing.Climb(_unit, _window);
            Assert.AreEqual(OutsideLanding, _unit.FakeOrders.MoveTargets.Single());
            Assert.IsTrue(_passage.IsOpen);
            Assert.AreEqual(4f, _noise);
        }

        [Test]
        public void FromTheStreetTheClimbLeadsIn()
        {
            _unit.Position = OutsideLanding;
            _climbing.Climb(_unit, _window);
            Assert.AreEqual(InsideLanding, _unit.FakeOrders.MoveTargets.Single());
        }

        [Test]
        public void FurtherAwayTheSoldierWalksUpFirst()
        {
            _unit.Position = new Vector3(5.5f, 0f, 4f);
            _climbing.Climb(_unit, _window);
            Assert.AreEqual(InsideLanding, _unit.FakeOrders.MoveTargets.Single());
            _climbing.Tick();
            Assert.IsFalse(_passage.IsOpen, "Still walking.");
            Assert.AreEqual(0f, _noise);

            Arrive();
            Assert.IsTrue(_passage.IsOpen);
            Assert.AreEqual(OutsideLanding, _unit.FakeOrders.MoveTargets.Last());
        }

        [Test]
        public void AnotherOrderCancelsTheClimb()
        {
            _unit.Position = new Vector3(5.5f, 0f, 4f);
            _climbing.Climb(_unit, _window);
            _unit.Orders.MoveTo(DoorTestKit.Hall);
            Arrive();
            Assert.IsFalse(_passage.IsOpen);
            Assert.AreEqual(2, _unit.FakeOrders.MoveTargets.Count);
        }

        [Test]
        public void TheWayClosesOnceTheSoldierIsSentElsewhere()
        {
            _climbing.Climb(_unit, _window);
            _unit.Orders.MoveTo(DoorTestKit.Hall);
            Assert.IsFalse(_passage.IsOpen);
        }

        [Test]
        public void PlanksPutUpMeanwhileStopTheClimb()
        {
            _unit.Position = new Vector3(5.5f, 0f, 4f);
            _climbing.Climb(_unit, _window);
            _window.Barricade();
            Arrive();
            Assert.IsFalse(_passage.IsOpen);
        }

        [Test]
        public void WhoArrivesWhileAnotherClimbsWaitsForTheirTurn()
        {
            _unit.Position = new Vector3(5.5f, 0f, 4f);
            _climbing.Climb(_unit, _window);
            _window.IsClimbed = true;
            Arrive();
            Assert.IsFalse(_passage.IsOpen);

            _window.IsClimbed = false;
            _climbing.Tick();
            Assert.IsTrue(_passage.IsOpen);
        }

        [Test]
        public void ABoardedWindowAClimbedOneAndAHurtSoldierDontWork()
        {
            _window.IsClimbed = true;
            Assert.IsFalse(_climbing.CanClimb(_unit, _window));
            _window.IsClimbed = false;
            Assert.IsTrue(_climbing.CanClimb(_unit, _window));
            _isFit = false;
            Assert.IsFalse(_climbing.CanClimb(_unit, _window));
            _isFit = true;
            _window.Barricade();
            Assert.IsFalse(_climbing.CanClimb(_unit, _window));
            _climbing.Climb(_unit, _window);
            Assert.IsEmpty(_unit.FakeOrders.MoveTargets);
        }

        private void Arrive()
        {
            _unit.Position = InsideLanding;
            _unit.FakeOrders.Arrive();
            _climbing.Tick();
        }
    }
}
