using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Intel;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Intel
{
    public sealed class OwnershipIntelTests
    {
        private const float FarAway = 40f;

        private GarrisonBuilding _building;
        private HouseLedger _ledger;
        private HouseClaim _red;
        private FakeVisibilityQuery _sight;
        private OwnershipIntel _intel;

        [SetUp]
        public void SetUp()
        {
            _building = FortificationTestHouse.CreateBuilding();
            _ledger = FortificationTestHouse.CreateLedger();
            _red = new HouseClaim(Team.Red, _ledger);
            _red.TryClaim(_building);
            _sight = new FakeVisibilityQuery();
            _intel = new OwnershipIntel(Team.Blue, new IntelSettings().WithCloseLook(15f).WithScoutReconLevel(4), _sight)
                .Track(_ledger, new List<GarrisonBuilding> { _building });
        }

        [Test]
        public void NeverLooked_OwnerUnknown()
        {
            Assert.IsFalse(_intel.TryGetKnownOwner(_building, out _));
            Assert.AreEqual(0, _intel.CountKnownOwnedBy(Team.Red));
        }

        [Test]
        public void CloseLook_LearnsTheOwner()
        {
            _intel.Observe(new[] { Observer(10f, 0) });

            Assert.IsTrue(_intel.TryGetKnownOwner(_building, out KnownOwner owner));
            Assert.IsTrue(owner.IsOwnedBy(Team.Red));
            Assert.AreEqual(1, _intel.CountKnownOwnedBy(Team.Red));
        }

        [Test]
        public void FarWithoutRecon_LearnsNothing()
        {
            _intel.Observe(new[] { Observer(FarAway, 3) });

            Assert.IsFalse(_intel.TryGetKnownOwner(_building, out _));
        }

        [Test]
        public void Scout_LearnsTheOwnerWithinTheirSight()
        {
            _intel.Observe(new[] { Observer(FarAway, 4) });

            Assert.IsTrue(_intel.TryGetKnownOwner(_building, out _));
        }

        [Test]
        public void DoorHiddenByFog_LearnsNothing()
        {
            _sight.Hide(_building.Entrance);

            _intel.Observe(new[] { Observer(1f, 10) });

            Assert.IsFalse(_intel.TryGetKnownOwner(_building, out _));
        }

        [Test]
        public void DeadObserver_LearnsNothing()
        {
            FakeObserver dead = Observer(1f, 0);
            dead.IsAlive = false;

            _intel.Observe(new[] { dead });

            Assert.IsFalse(_intel.TryGetKnownOwner(_building, out _));
        }

        [Test]
        public void KnowledgeGoesStaleUntilLookedAtAgain()
        {
            _intel.Observe(new[] { Observer(1f, 0) });
            _red.TryGetHouse(_building, out ClaimedHouse house);

            house.TakeDamage(house.MaxHealth);

            Assert.IsTrue(_intel.TryGetKnownOwner(_building, out KnownOwner stale));
            Assert.IsTrue(stale.IsOwnedBy(Team.Red));
            _intel.Observe(new[] { Observer(1f, 0) });
            Assert.IsTrue(_intel.TryGetKnownOwner(_building, out KnownOwner fresh));
            Assert.IsFalse(fresh.IsStanding);
        }

        [Test]
        public void OwnStandingHouse_AlwaysKnown()
        {
            var redIntel = new OwnershipIntel(Team.Red, new IntelSettings(), _sight).Track(_ledger, new[] { _building });

            Assert.IsTrue(redIntel.TryGetKnownOwner(_building, out KnownOwner owner));
            Assert.IsTrue(owner.IsOwnedBy(Team.Red));
        }

        [Test]
        public void NobodyEverClaimed_KnownAsUnoccupied()
        {
            GarrisonBuilding other = FortificationTestHouse.CreateBuilding();
            var intel = new OwnershipIntel(Team.Blue, new IntelSettings(), new FakeVisibilityQuery()).Track(_ledger, new[] { other });

            intel.Observe(new[] { new FakeObserver(other.Entrance, 0, 10f) });

            Assert.IsTrue(intel.TryGetKnownOwner(other, out KnownOwner owner));
            Assert.IsNull(owner.Owner);
        }

        [Test]
        public void UntrackedUse_Throws()
        {
            var intel = new OwnershipIntel(Team.Blue, new IntelSettings(), _sight);

            Assert.Throws<InvalidOperationException>(() => intel.TryGetKnownOwner(_building, out _));
        }

        [Test]
        public void Settings_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new IntelSettings().WithCloseLook(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new IntelSettings().WithScoutReconLevel(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new IntelSettings().WithLastKnownMarkerSeconds(0f));
        }

        private FakeObserver Observer(float metresFromDoor, int recon)
        {
            return new FakeObserver(_building.Entrance + new Vector3(metresFromDoor, 0f, 0f), recon, 50f);
        }
    }
}
