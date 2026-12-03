using System;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Territory
{
    public sealed class TerritoryMapTests
    {
        private TerritoryTestTown _town;

        [SetUp]
        public void SetUp()
        {
            _town = new TerritoryTestTown();
        }

        [Test]
        public void FullOwnerOf_NobodyWhileABuildingInTheBlockIsFree()
        {
            _town.Claim(_town.Blue, _town.West1);

            Assert.IsNull(_town.Map.FullOwnerOf(_town.Blocks.BlockOf(_town.West1)));
            Assert.IsFalse(_town.Map.IsInOwnersFullBlock(_town.West1));
        }

        [Test]
        public void FullOwnerOf_TheTeamThatOwnsEveryBuildingInTheBlock()
        {
            _town.Claim(_town.Blue, _town.West1);
            _town.Claim(_town.Blue, _town.West2);

            Assert.AreEqual(Team.Blue, _town.Map.FullOwnerOf(_town.Blocks.BlockOf(_town.West1)));
            Assert.AreEqual(1, _town.Map.FullBlockCount(Team.Blue));
            Assert.IsTrue(_town.Map.IsInOwnersFullBlock(_town.West2));
        }

        [Test]
        public void FullOwnerOf_NobodyWhenTheTeamsShareTheBlock()
        {
            _town.Claim(_town.Blue, _town.West1);
            _town.Claim(_town.Red, _town.West2);

            Assert.IsNull(_town.Map.FullOwnerOf(_town.Blocks.BlockOf(_town.West1)));
        }

        [Test]
        public void FullOwnerOf_ADestroyedHouseBreaksTheBlock()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse second = _town.Claim(_town.Blue, _town.West2);
            Assume.That(_town.Map.FullBlockCount(Team.Blue), Is.EqualTo(1));

            second.TakeDamage(second.MaxHealth);

            Assert.AreEqual(0, _town.Map.FullBlockCount(Team.Blue));
        }

        [Test]
        public void IsConnected_TheBaseAndHousesInItsBlock()
        {
            ClaimedHouse home = _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse neighbour = _town.Claim(_town.Blue, _town.West2);

            Assert.IsTrue(_town.Map.IsConnected(home));
            Assert.IsTrue(_town.Map.IsConnected(neighbour));
        }

        [Test]
        public void IsConnected_FalseWhenNoOwnedBlockBridgesTheGap()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse far = _town.Claim(_town.Blue, _town.East);

            Assert.IsFalse(_town.Map.IsConnected(far));
        }

        [Test]
        public void IsConnected_TrueOnceAChainOfOwnedBlocksLinksIt()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse far = _town.Claim(_town.Blue, _town.East);

            _town.Claim(_town.Blue, _town.Middle);

            Assert.IsTrue(_town.Map.IsConnected(far));
        }

        [Test]
        public void IsConnected_LosingTheLinkIsolatesTheHousesBeyondIt()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse link = _town.Claim(_town.Blue, _town.Middle);
            ClaimedHouse far = _town.Claim(_town.Blue, _town.East);
            Assume.That(_town.Map.IsConnected(far), Is.True);

            link.TakeDamage(link.MaxHealth);

            Assert.IsFalse(_town.Map.IsConnected(far));
        }

        [Test]
        public void IsConnected_TheOtherTeamsBlockDoesNotLink()
        {
            _town.Claim(_town.Blue, _town.West1);
            _town.Claim(_town.Red, _town.Middle);
            ClaimedHouse far = _town.Claim(_town.Blue, _town.East);

            Assert.IsFalse(_town.Map.IsConnected(far));
        }

        [Test]
        public void IsConnected_FalseForAnUnownedHouse()
        {
            ClaimedHouse house = _town.Claim(_town.Blue, _town.West1);
            house.TakeDamage(house.MaxHealth);

            Assert.IsFalse(_town.Map.IsConnected(house));
        }

        [Test]
        public void IsConnected_AnUntrackedTeamOwningHouses_Throws()
        {
            HouseLedger ledger = FortificationTestHouse.CreateLedger();
            var map = new TerritoryMap(_town.Blocks, ledger);
            var claim = new HouseClaim(Team.Blue, ledger);
            claim.TryClaim(_town.West1);
            claim.TryGetHouse(_town.West1, out ClaimedHouse house);

            Assert.Throws<InvalidOperationException>(() => map.IsConnected(house));
        }

        [Test]
        public void TrackBase_AClaimOnAnotherLedger_Throws()
        {
            var claim = new HouseClaim(Team.Blue, FortificationTestHouse.CreateLedger());

            Assert.Throws<ArgumentException>(() => _town.Map.TrackBase(claim));
        }
    }
}
