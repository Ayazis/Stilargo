using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalIntelTests
    {
        private static readonly Vector3 Spot = new Vector3(20f, 0f, 0f);

        private RivalTestWorld _test;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
        }

        [Test]
        public void VisibleUnit_IsRemembered()
        {
            _test.AddPlayerUnit(Spot);

            _test.Observe();

            Assert.AreEqual(1, _test.Intel.KnownUnitCount);
            Assert.AreEqual(1, _test.Intel.CountNear(Spot, 1f));
            Assert.AreEqual(0, _test.Intel.CountNear(Vector3.Zero, 1f));
        }

        [Test]
        public void HiddenUnit_IsNotSeen()
        {
            _test.AddPlayerUnit(Spot);
            _test.Sight.Hide(Spot);

            _test.Observe();

            Assert.AreEqual(0, _test.Intel.KnownUnitCount);
        }

        [Test]
        public void UnitThatMovedOutOfSight_IsRememberedWhereItWasUntilMemoryRunsOut()
        {
            FakeCombatTarget unit = _test.AddPlayerUnit(Spot);
            _test.Observe();
            var hidden = new Vector3(60f, 0f, 0f);
            unit.Position = hidden;
            _test.Sight.Hide(hidden);
            _test.Sight.Hide(Spot);

            _test.Intel.Observe(RivalTestWorld.MemorySeconds / 2f, _test.Ledger.Houses);
            Assert.AreEqual(1, _test.Intel.CountNear(Spot, 1f));
            _test.Intel.Observe(RivalTestWorld.MemorySeconds, _test.Ledger.Houses);

            Assert.AreEqual(0, _test.Intel.KnownUnitCount);
        }

        [Test]
        public void RememberedSpotSeenEmpty_IsForgotten()
        {
            FakeCombatTarget unit = _test.AddPlayerUnit(Spot);
            _test.Observe();
            var hidden = new Vector3(60f, 0f, 0f);
            unit.Position = hidden;
            _test.Sight.Hide(hidden);

            _test.Intel.Observe(0.1f, _test.Ledger.Houses);

            Assert.AreEqual(0, _test.Intel.KnownUnitCount);
        }

        [Test]
        public void DeadUnit_IsForgotten()
        {
            FakeCombatTarget unit = _test.AddPlayerUnit(Spot);
            _test.Observe();

            unit.TakeDamage(1f);
            _test.Observe();

            Assert.AreEqual(0, _test.Intel.KnownUnitCount);
        }

        [Test]
        public void House_IsKnownOnceItsDoorWasSeen()
        {
            ClaimedHouse house = _test.ClaimHouse();
            _test.Sight.Hide(house.Position);
            _test.Observe();
            Assert.IsFalse(_test.Intel.HasSeen(house));

            var openSight = new RivalTestWorld();
            ClaimedHouse seen = openSight.ClaimHouse();
            openSight.Observe();

            Assert.IsTrue(openSight.Intel.HasSeen(seen));
            Assert.AreSame(seen, openSight.Intel.KnownHousesOf(Team.Blue).Single());
        }

        [Test]
        public void KnownHouses_SkipRuins()
        {
            ClaimedHouse house = _test.ClaimHouse();
            _test.Observe();

            house.TakeDamage(house.MaxHealth);

            CollectionAssert.IsEmpty(_test.Intel.KnownHousesOf(Team.Blue));
        }

        [Test]
        public void Observe_InvalidDelta_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _test.Intel.Observe(-1f, _test.Ledger.Houses));
        }
    }
}
