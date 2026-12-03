using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hud;
using Stilargo.Core.Intel;
using Stilargo.Core.Rival;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Intel
{
    public sealed class OwnerReportTests
    {
        private GarrisonBuilding _building;
        private HouseLedger _ledger;
        private ClaimTarget _target;
        private OwnershipIntel _intel;

        [SetUp]
        public void SetUp()
        {
            _building = FortificationTestHouse.CreateBuilding();
            _ledger = FortificationTestHouse.CreateLedger();
            new HouseClaim(Team.Red, _ledger).TryClaim(_building);
            var blue = new HouseClaim(Team.Blue, _ledger);
            var selection = new Stilargo.Core.Selection.BuildingSelection();
            selection.Select(_building);
            _target = new ClaimTarget(blue, new ClaimCandidatePicker(new List<GarrisonBuilding> { _building }), selection);
            _intel = new OwnershipIntel(Team.Blue, new IntelSettings(), new FakeVisibilityQuery()).Track(_ledger, new[] { _building });
        }

        [Test]
        public void Describe_UnknownOwner_HidesItAndTheHealth()
        {
            string line = new OwnerReport(_intel).Describe(_target);

            StringAssert.Contains(OwnerReport.OwnerUnknown, line);
            StringAssert.DoesNotContain("HP", line);
            Assert.IsFalse(new OwnerReport(_intel).IsBelievedRival(_target));
        }

        [Test]
        public void Describe_KnownRival_SaysRival()
        {
            _intel.Observe(new[] { new FakeObserver(_building.Entrance, 0, 10f) });

            StringAssert.Contains(BuildingInfo.Rival, new OwnerReport(_intel).Describe(_target));
            Assert.IsTrue(new OwnerReport(_intel).IsBelievedRival(_target));
        }

        [Test]
        public void RivalIntel_WithOwnership_KnowsOnlyMadeOutHouses()
        {
            var redLedgerClaim = new HouseClaim(Team.Blue, _ledger);
            GarrisonBuilding blueBuilding = FortificationTestHouse.CreateBuilding();
            redLedgerClaim.TryClaim(blueBuilding);
            var redOwnership = new OwnershipIntel(Team.Red, new IntelSettings(), new FakeVisibilityQuery()).Track(_ledger, new[] { blueBuilding });
            var intel = new RivalIntel(new List<ICombatTarget>(), new FakeVisibilityQuery(), 10f).UseOwnership(redOwnership);
            intel.Observe(0f, _ledger.Houses);
            Assert.IsEmpty(intel.KnownHousesOf(Team.Blue));

            redOwnership.Observe(new[] { new FakeObserver(blueBuilding.Entrance + new Vector3(3f, 0f, 0f), 0, 10f) });
            intel.Observe(0f, _ledger.Houses);

            CollectionAssert.IsNotEmpty(intel.KnownHousesOf(Team.Blue));
        }
    }
}
