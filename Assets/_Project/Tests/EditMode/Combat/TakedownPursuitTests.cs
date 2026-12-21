using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class TakedownPursuitTests
    {
        private FakeSelectable _soldier;
        private UnitCombat _combat;
        private SurvivorGear _gear;
        private FakeTakedownVictim _victim;
        private StealthSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _soldier = new FakeSelectable(Vector3.Zero);
            _combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(20f));
            _gear = new SurvivorGear(new GearSettings());
            _gear.TakeKnife();
            _combat.Carry(_gear);
            _combat.SetStance(new HoldStance());
            _victim = new FakeTakedownVictim { Facing = Vector3.UnitZ };
            _victim.Body.Position = new Vector3(0f, 0f, 8f);
            _settings = new StealthSettings();
        }

        [Test]
        public void CrouchesAndWalksToTheBlindSpot()
        {
            TakedownPursuit pursuit = Start();

            Assert.AreEqual(TakedownState.Closing, pursuit.Tick(0.1f));

            Assert.AreEqual(Posture.Crouched, _combat.Movement.Current);
            var orders = (FakeUnitOrders)_soldier.Orders;
            Assert.AreEqual(1, orders.MoveTargets.Count);
            Assert.AreEqual(8f - _settings.TakedownStandOff, orders.MoveTargets[0].Z, 0.001f);
        }

        [Test]
        public void StabsAsSoonAsItIsBehindAndInReach()
        {
            TakedownPursuit pursuit = Start();
            pursuit.Tick(0.1f);
            _victim.Body.Position = Vector3.UnitZ;
            Look();

            Assert.AreEqual(TakedownState.Struck, pursuit.Tick(0.1f));
        }

        [Test]
        public void HoldsTheVictimStillAndTakesItDownWhenTheBladeLands()
        {
            TakedownPursuit pursuit = Start();
            _victim.Body.Position = Vector3.UnitZ;
            Look();
            pursuit.Tick(0.1f);
            Assert.Greater(_victim.HeldSeconds, 0f);
            Assert.IsFalse(_victim.IsTakenDown);

            _combat.Tick(ContactTiming.ContactSeconds(HandAction.Takedown), new CombatSituation(
                new UnitCombatPose(_soldier.Position, _soldier.Position), false, new List<ICombatTarget> { _victim.Body }));

            Assert.IsTrue(_victim.IsTakenDown);
        }

        [Test]
        public void ClosesToArmsLengthBeforeStabbing()
        {
            TakedownPursuit pursuit = Start();
            _victim.Body.Position = new Vector3(0f, 0f, _settings.TakedownStrikeMetres + 0.2f);
            Look();

            Assert.AreEqual(TakedownState.Closing, pursuit.Tick(0.1f));
        }

        [Test]
        public void KeepsClosingWhileInFrontOfTheVictim()
        {
            TakedownPursuit pursuit = Start();
            _victim.Facing = -Vector3.UnitZ;
            _victim.Body.Position = Vector3.UnitZ;
            Look();

            Assert.AreEqual(TakedownState.Closing, pursuit.Tick(0.1f));
        }

        [Test]
        public void EndsWhenTheVictimNotices()
        {
            TakedownPursuit pursuit = Start();
            _victim.IsUnaware = false;

            Assert.AreEqual(TakedownState.Noticed, pursuit.Tick(0.1f));
        }

        [Test]
        public void AnotherOrderOrStandingUpCallsItOff()
        {
            TakedownPursuit ordered = Start();
            ordered.Tick(0.1f);
            _soldier.Orders.MoveTo(Vector3.UnitX);
            Assert.AreEqual(TakedownState.CalledOff, ordered.Tick(0.1f));

            TakedownPursuit stood = Start();
            _combat.Movement.Choose(Posture.Standing);
            Assert.AreEqual(TakedownState.CalledOff, stood.Tick(0.1f));
        }

        private TakedownPursuit Start()
        {
            return new TakedownPursuit(_soldier, _combat, _victim, _settings);
        }

        private void Look()
        {
            var enemies = new List<ICombatTarget> { _victim.Body };
            _combat.Tick(0.1f, new CombatSituation(new UnitCombatPose(_soldier.Position, _soldier.Position), false, enemies));
        }
    }
}
