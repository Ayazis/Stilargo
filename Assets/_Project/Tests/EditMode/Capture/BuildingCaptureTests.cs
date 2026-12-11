using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.Economy;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Capture
{
    public sealed class BuildingCaptureTests
    {
        private const int Rooms = 2;
        private const float SecondsPerRoom = 8f;

        private GarrisonBuilding _building;
        private HouseLedger _ledger;
        private HouseClaim _blue;
        private Wallet _blueWallet;
        private FakeVisibilityQuery _blueSight;
        private BuildingCapture _capture;

        [SetUp]
        public void SetUp()
        {
            _building = FortificationTestHouse.CreateBuilding();
            _ledger = FortificationTestHouse.CreateLedger();
            _blueWallet = new Wallet();
            _blueSight = new FakeVisibilityQuery();
            _blueSight.Hide(_building.Entrance);
            var settings = new CaptureSettings().WithSearch(SecondsPerRoom, 0.5f, 3).WithLoot(1f, 20, 20);
            _capture = new BuildingCapture(settings, new FakeInteriors(Rooms), new FakeOccupantTeams())
                .Track(new List<GarrisonBuilding> { _building })
                .WatchLedger(_ledger)
                .WithSight(Team.Blue, _blueSight)
                .WithLootWallet(Team.Blue, _blueWallet)
                .WithRandom(new FakeRandomSource(0f));
            _blue = new HouseClaim(Team.Blue, _ledger).WithClaimPermit(_capture);
        }

        [Test]
        public void Status_NeverSeen_IsUnknown()
        {
            _capture.Tick(0f);

            Assert.AreEqual(BuildingStatus.Unknown, _capture.StatusOf(_building, Team.Blue));
        }

        [Test]
        public void Status_Seen_IsExplored()
        {
            _capture.WithSight(Team.Blue, new FakeVisibilityQuery());

            _capture.Tick(0f);

            Assert.AreEqual(BuildingStatus.Explored, _capture.StatusOf(_building, Team.Blue));
        }

        [Test]
        public void Status_UnitInside_IsOccupied_ThenClaimed()
        {
            Enter(Team.Blue);
            Assert.AreEqual(BuildingStatus.Occupied, _capture.StatusOf(_building, Team.Blue));

            _capture.Tick(Rooms * SecondsPerRoom);
            Assert.IsTrue(_blue.TryClaim(_building));

            Assert.AreEqual(BuildingStatus.Claimed, _capture.StatusOf(_building, Team.Blue));
        }

        [Test]
        public void Search_OneSearcher_TakesTheConfiguredTimePerRoom()
        {
            Enter(Team.Blue);

            _capture.Tick(SecondsPerRoom);

            Assert.AreEqual(1, _capture.SearchOf(_building, Team.Blue).RoomsSearched);
            Assert.IsFalse(_blue.CanClaim(_building));
        }

        [Test]
        public void Search_MoreSearchers_GoFasterUpToTheCap()
        {
            for (int unit = 0; unit < 5; unit++)
            {
                Enter(Team.Blue);
            }

            // Three count: 1 + 0.5 + 0.5 = twice one searcher's speed.
            _capture.Tick(SecondsPerRoom);

            Assert.IsTrue(_capture.SearchOf(_building, Team.Blue).IsComplete);
        }

        [Test]
        public void Search_EnemyInside_PausesAndBlocksTheClaim()
        {
            Enter(Team.Blue);
            Enter(Team.Red);

            _capture.Tick(Rooms * SecondsPerRoom);

            Assert.AreEqual(0f, _capture.SearchOf(_building, Team.Blue).Fraction);
            Assert.IsTrue(_capture.HasEnemiesInside(_building, Team.Blue));
            Assert.IsFalse(_blue.CanClaim(_building));
        }

        [Test]
        public void Search_ProgressIsKeptWhenUnitsLeave()
        {
            FakeOccupant unit = Enter(Team.Blue);
            _capture.Tick(SecondsPerRoom * 1.5f);
            _building.Release(unit);

            _capture.Tick(100f);

            Assert.AreEqual(0.75f, _capture.SearchOf(_building, Team.Blue).Fraction, 1e-4f);
            Assert.AreEqual(BuildingStatus.Explored, _capture.StatusOf(_building, Team.Blue));
        }

        [Test]
        public void Claim_SearchedButNobodyInside_IsRefused()
        {
            FakeOccupant unit = Enter(Team.Blue);
            _capture.Tick(Rooms * SecondsPerRoom);
            _building.Release(unit);

            Assert.IsTrue(_blue.CanTake(_building));
            Assert.IsFalse(_blue.CanClaim(_building));
        }

        [Test]
        public void RoomSearched_PaysLootIntoTheTeamsWallet()
        {
            var found = new List<int>();
            _capture.RoomSearched += (building, team, money) => found.Add(money);
            Enter(Team.Blue);

            _capture.Tick(Rooms * SecondsPerRoom);

            CollectionAssert.AreEqual(new[] { 20, 20 }, found);
            Assert.AreEqual(40, _blueWallet.Balance);
        }

        [Test]
        public void Search_TeamWithoutWallet_FindsNothing()
        {
            Enter(Team.Red);

            _capture.Tick(Rooms * SecondsPerRoom);

            Assert.IsTrue(_capture.SearchOf(_building, Team.Red).IsComplete);
            Assert.AreEqual(0, _blueWallet.Balance);
        }

        [Test]
        public void HouseFalls_EveryTeamMustSearchAgain()
        {
            Enter(Team.Blue);
            _capture.Tick(Rooms * SecondsPerRoom);
            _blue.TryClaim(_building);
            _blue.TryGetHouse(_building, out ClaimedHouse house);

            house.TakeDamage(house.MaxHealth);

            Assert.AreEqual(0f, _capture.SearchOf(_building, Team.Blue).Fraction);
            Assert.IsFalse(_blue.CanClaim(_building));
        }

        [Test]
        public void Tick_InvalidDelta_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _capture.Tick(-1f));
        }

        [Test]
        public void SearchOrders_WithoutAnOrderUnitsInsideDoNotSearch()
        {
            _capture.RequireSearchOrders(Team.Blue);
            Enter(Team.Blue);

            _capture.Tick(Rooms * SecondsPerRoom);

            Assert.IsFalse(_capture.SearchOf(_building, Team.Blue).HasStarted);
            Assert.IsTrue(_capture.CanOrderSearch(_building, Team.Blue));
            Assert.IsFalse(_blue.CanClaim(_building));
        }

        [Test]
        public void SearchOrders_AfterAnOrderTheSearchRunsAndTheClaimOpens()
        {
            _capture.RequireSearchOrders(Team.Blue);
            Enter(Team.Blue);

            Assert.IsTrue(_capture.OrderSearch(_building, Team.Blue));
            _capture.Tick(Rooms * SecondsPerRoom);

            Assert.IsTrue(_capture.SearchOf(_building, Team.Blue).IsComplete);
            Assert.IsTrue(_blue.TryClaim(_building));
        }

        [Test]
        public void SearchOrders_CannotBeGivenWithNobodyInside()
        {
            _capture.RequireSearchOrders(Team.Blue);

            Assert.IsFalse(_capture.OrderSearch(_building, Team.Blue));
        }

        [Test]
        public void SearchOrders_CannotBeGivenTwice()
        {
            _capture.RequireSearchOrders(Team.Blue);
            Enter(Team.Blue);
            _capture.OrderSearch(_building, Team.Blue);

            Assert.IsFalse(_capture.CanOrderSearch(_building, Team.Blue));
        }

        [Test]
        public void SearchOrders_AnOrderOutlastsUnitsLeavingAndComingBack()
        {
            _capture.RequireSearchOrders(Team.Blue);
            FakeOccupant unit = Enter(Team.Blue);
            _capture.OrderSearch(_building, Team.Blue);
            _capture.Tick(SecondsPerRoom);
            _building.Release(unit);

            Enter(Team.Blue);
            _capture.Tick(SecondsPerRoom);

            Assert.IsTrue(_capture.SearchOf(_building, Team.Blue).IsComplete);
        }

        [Test]
        public void SearchOrders_ATeamSearchingWithoutOrdersNeedsNone()
        {
            _capture.RequireSearchOrders(Team.Blue).SearchWithoutOrders(Team.Blue);
            Enter(Team.Blue);

            _capture.Tick(SecondsPerRoom);

            Assert.IsTrue(_capture.SearchOf(_building, Team.Blue).HasStarted);
            Assert.IsFalse(_capture.CanOrderSearch(_building, Team.Blue));
        }

        private FakeOccupant Enter(Team team)
        {
            var unit = new FakeOccupant(team);
            Assert.IsTrue(_building.TryOccupy(unit, out _), "The test building ran out of slots.");
            return unit;
        }
    }
}
