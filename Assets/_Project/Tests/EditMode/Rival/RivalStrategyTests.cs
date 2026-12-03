using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Rival;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalStrategyTests
    {
        private RivalTestWorld _test;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
        }

        [Test]
        public void Scavenge_LootNearby_IsWanted()
        {
            Assert.AreEqual(_test.Settings.Scores.Scavenge, _test.Strategies.Scavenge.Score(_test.World), 1e-4f);
        }

        [Test]
        public void Scavenge_RivalIsRich_IsNotWanted()
        {
            _test.RivalWallet.Deposit(_test.Settings.Economy.ComfortMoney);

            Assert.AreEqual(0f, _test.Strategies.Scavenge.Score(_test.World));
        }

        [Test]
        public void Scavenge_NothingToFetch_IsNotWanted()
        {
            _test.Cache.Take();

            Assert.AreEqual(0f, _test.Strategies.Scavenge.Score(_test.World));
        }

        [Test]
        public void Scavenge_Enter_SendsUnitsToTheCache()
        {
            _test.Strategies.Scavenge.Enter(_test.World);

            Assert.AreEqual(RivalTestWorld.CachePosition, _test.Units[0].FakeOrders.LastTarget);
            Assert.AreEqual(RivalTestWorld.CachePosition, _test.Units[1].FakeOrders.LastTarget);
        }

        [Test]
        public void Scavenge_CarryingUnit_GoesHomeToTheBaseHouse()
        {
            ClaimedHouse home = _test.ClaimRivalHouse();
            FakeRivalUnit unit = _test.Units[0];
            unit.Position = RivalTestWorld.CachePosition;
            unit.Carrier.PickUp(_test.Cache);

            _test.Strategies.Scavenge.Enter(_test.World);

            Assert.AreEqual(home.Position, unit.FakeOrders.LastTarget);
        }

        [Test]
        public void Contest_Enter_SpreadsUnitsAroundTheHill()
        {
            _test.Strategies.ContestHill.Enter(_test.World);

            Vector3 first = _test.Units[0].FakeOrders.LastTarget;
            Vector3 second = _test.Units[1].FakeOrders.LastTarget;
            Assert.AreNotEqual(first, second);
            Assert.IsTrue(_test.Hill.Zone.Contains(first));
            Assert.IsTrue(_test.Hill.Zone.Contains(second));
        }

        [Test]
        public void Contest_IdleUnitOffTheHill_IsSentBack()
        {
            IRivalStrategy contest = _test.Strategies.ContestHill;
            contest.Enter(_test.World);
            _test.ArriveAll();
            FakeRivalUnit straggler = _test.Units[0];
            straggler.Position = RivalTestWorld.Start;
            int ordersBefore = straggler.FakeOrders.MoveTargets.Count;

            contest.Tick(_test.World, 0.1f);

            Assert.AreEqual(ordersBefore + 1, straggler.FakeOrders.MoveTargets.Count);
            Assert.AreEqual(ordersBefore, _test.Units[1].FakeOrders.MoveTargets.Count);
        }

        [Test]
        public void Contest_PlayerOnTheHill_IsMoreUrgent()
        {
            float calm = _test.Strategies.ContestHill.Score(_test.World);
            _test.PutPlayerOnHill();

            Assert.Greater(_test.Strategies.ContestHill.Score(_test.World), calm);
        }

        [Test]
        public void Contest_OutnumberedAtTheHill_IsLessWanted()
        {
            float calm = _test.Strategies.ContestHill.Score(_test.World);
            for (int index = 0; index < 6; index++)
            {
                _test.AddPlayerUnit(RivalTestWorld.HillCenter);
            }

            _test.Observe();

            Assert.Less(_test.Strategies.ContestHill.Score(_test.World), calm);
        }

        [Test]
        public void Raid_NoKnownPlayerHouse_IsNotWanted()
        {
            ClaimedHouse house = _test.ClaimHouse();
            _test.Sight.Hide(house.Position);
            _test.Observe();

            Assert.AreEqual(0f, _test.Strategies.RaidHouse.Score(_test.World));
        }

        [Test]
        public void Raid_SeenPlayerHouse_IsWanted()
        {
            _test.ClaimHouse();
            _test.Observe();

            Assert.AreEqual(_test.Settings.Scores.Raid, _test.Strategies.RaidHouse.Score(_test.World), 1e-4f);
        }

        [Test]
        public void Raid_Enter_SendsUnitsToSeparateCoverNearTheHouse()
        {
            ClaimedHouse house = _test.ClaimHouse();
            Vector3 near = house.Position + new Vector3(2f, 0f, 0f);
            Vector3 farther = house.Position + new Vector3(4f, 0f, 0f);
            _test.Cover.Add(near);
            _test.Cover.Add(farther);
            _test.Observe();

            _test.Strategies.RaidHouse.Enter(_test.World);

            Assert.AreEqual(near, _test.Units[0].FakeOrders.LastTarget);
            Assert.AreEqual(farther, _test.Units[1].FakeOrders.LastTarget);
        }

        [Test]
        public void Raid_NoCover_SendsUnitsToTheDoor()
        {
            ClaimedHouse house = _test.ClaimHouse();
            _test.Observe();

            _test.Strategies.RaidHouse.Enter(_test.World);

            Assert.AreEqual(house.Position, _test.Units[0].FakeOrders.LastTarget);
        }

        [Test]
        public void ClaimHouse_FreeBuildingNearHome_IsWanted()
        {
            Assert.AreEqual(_test.Settings.Scores.ClaimHouse, _test.Strategies.ClaimHouse.Score(_test.World), 1e-4f);
        }

        [Test]
        public void ClaimHouse_EnoughHouses_IsNotWanted()
        {
            _test.Settings.Economy.WithGrowth(8, 1, 60f);
            _test.ClaimRivalHouse();

            Assert.AreEqual(0f, _test.Strategies.ClaimHouse.Score(_test.World));
        }

        [Test]
        public void ClaimHouse_FreeBuildingTooFar_IsNotWanted()
        {
            _test.Settings.Economy.WithGrowth(8, 2, 0.1f);

            Assert.AreEqual(0f, _test.Strategies.ClaimHouse.Score(_test.World));
        }

        [Test]
        public void ClaimHouse_Enter_SendsUnitsInsideToSearch()
        {
            _test.Strategies.ClaimHouse.Enter(_test.World);

            Assert.IsTrue(_test.Units[0].IsBoundFor(_test.FreeBuilding));
            Assert.IsTrue(_test.Units[1].IsBoundFor(_test.FreeBuilding));
        }

        [Test]
        public void ClaimHouse_ClaimsOnlyOnceTheSearchAllowsIt()
        {
            var permit = new FakeClaimPermit();
            _test.RivalClaim.WithClaimPermit(permit);
            IRivalStrategy claim = _test.Strategies.ClaimHouse;
            claim.Enter(_test.World);

            claim.Tick(_test.World, 0.1f);
            Assert.IsFalse(_test.RivalClaim.TryGetHouse(_test.FreeBuilding, out _));

            permit.IsAllowed = true;
            claim.Tick(_test.World, 0.1f);
            Assert.IsTrue(_test.RivalClaim.TryGetHouse(_test.FreeBuilding, out _));
        }

        [Test]
        public void Confiscate_SeenRuin_IsWanted()
        {
            _test.CreateRuin();
            _test.Observe();

            Assert.Greater(_test.Strategies.ConfiscateHouse.Score(_test.World), 0f);
        }

        [Test]
        public void Confiscate_UnseenRuin_IsNotWanted()
        {
            ClaimedHouse ruin = _test.CreateRuin();
            _test.Sight.Hide(ruin.Position);
            _test.Observe();

            Assert.AreEqual(0f, _test.Strategies.ConfiscateHouse.Score(_test.World));
        }

        [Test]
        public void Confiscate_UnitReachesTheRuin_ClaimsItForTheRival()
        {
            ClaimedHouse ruin = _test.CreateRuin();
            _test.Observe();
            IRivalStrategy confiscate = _test.Strategies.ConfiscateHouse;
            confiscate.Enter(_test.World);
            _test.Units[0].Position = ruin.Position;

            confiscate.Tick(_test.World, 0.1f);

            Assert.IsTrue(ruin.IsOwnedBy(Team.Red));
            Assert.AreSame(ruin, _test.RivalClaim.House);
        }

        [Test]
        public void Defend_NoThreat_IsNotWanted()
        {
            _test.ClaimRivalHouse();
            _test.Observe();

            Assert.AreEqual(0f, _test.Strategies.DefendHouse.Score(_test.World));
        }

        [Test]
        public void Defend_PlayerUnitNearOwnHouse_GarrisonsIt()
        {
            ClaimedHouse home = _test.ClaimRivalHouse();
            _test.AddPlayerUnit(home.Position + new Vector3(5f, 0f, 0f));
            _test.Observe();

            Assert.AreEqual(_test.Settings.Scores.DefendHouse, _test.Strategies.DefendHouse.Score(_test.World), 1e-4f);
            _test.Strategies.DefendHouse.Enter(_test.World);

            Assert.IsTrue(_test.Units[0].IsBoundFor(home.Building));
            Assert.IsTrue(_test.Units[1].IsBoundFor(home.Building));
        }

        [Test]
        public void Regroup_BadlyOutnumbered_IsWanted()
        {
            for (int index = 0; index < 5; index++)
            {
                _test.AddPlayerUnit(new Vector3(100f, 0f, index));
            }

            _test.Observe();

            Assert.AreEqual(_test.Settings.Scores.Regroup, _test.Strategies.Regroup.Score(_test.World), 1e-4f);
        }

        [Test]
        public void Regroup_EvenOdds_IsNotWanted()
        {
            _test.AddPlayerUnit(new Vector3(100f, 0f, 0f));
            _test.AddPlayerUnit(new Vector3(100f, 0f, 1f));
            _test.Observe();

            Assert.AreEqual(0f, _test.Strategies.Regroup.Score(_test.World));
        }

        [Test]
        public void Regroup_WithoutHouse_GathersAtTheStart()
        {
            foreach (FakeRivalUnit unit in _test.Units)
            {
                unit.Position = RivalTestWorld.HillCenter;
            }

            _test.Strategies.Regroup.Enter(_test.World);

            Assert.AreEqual(RivalTestWorld.Start, _test.Units[0].FakeOrders.LastTarget);
        }

        [Test]
        public void Regroup_WithHouse_GarrisonsTheBase()
        {
            ClaimedHouse home = _test.ClaimRivalHouse();

            _test.Strategies.Regroup.Enter(_test.World);

            Assert.IsTrue(_test.Units[0].IsBoundFor(home.Building));
        }

        [Test]
        public void Scout_NoKnownPlayerHouse_HeadsForThePlayersEntry()
        {
            Assert.AreEqual(_test.Settings.Scores.Scout, _test.Strategies.Scout.Score(_test.World), 1e-4f);

            _test.Strategies.Scout.Enter(_test.World);

            Assert.AreEqual(RivalTestWorld.PlayerEntry, _test.Units[0].FakeOrders.LastTarget);
        }

        [Test]
        public void Scout_EveryoneArrived_WalksOnToTheHill()
        {
            IRivalStrategy scout = _test.Strategies.Scout;
            scout.Enter(_test.World);
            _test.ArriveAll();

            scout.Tick(_test.World, 0.1f);

            Assert.AreEqual(RivalTestWorld.HillCenter, _test.Units[0].FakeOrders.LastTarget);
        }

        [Test]
        public void Scout_PlayerHouseSeen_IsNotWanted()
        {
            _test.ClaimHouse();
            _test.Observe();

            Assert.AreEqual(0f, _test.Strategies.Scout.Score(_test.World));
        }

        [Test]
        public void WithdrawnAndDeadUnits_GetNoOrders()
        {
            _test.Units[0].IsAlive = false;
            var extra = new FakeRivalUnit(RivalTestWorld.Start);
            _test.Squad.Add(extra);
            _test.Squad.Withdraw(extra);

            _test.Strategies.ContestHill.Enter(_test.World);

            CollectionAssert.IsEmpty(_test.Units[0].FakeOrders.MoveTargets);
            CollectionAssert.IsEmpty(extra.FakeOrders.MoveTargets);
            Assert.AreEqual(1, _test.Units[1].FakeOrders.MoveTargets.Count);
        }

        [Test]
        public void SendUnlessNear_WithinTolerance_GivesNoOrder()
        {
            var unit = new FakeRivalUnit(Vector3.Zero);

            RivalSquad.SendUnlessNear(unit, new Vector3(0.5f, 9f, 0f), 1f);

            CollectionAssert.IsEmpty(unit.FakeOrders.MoveTargets);
        }

        [Test]
        public void SendUnlessNear_BeyondTolerance_Orders()
        {
            var unit = new FakeRivalUnit(Vector3.Zero);

            RivalSquad.SendUnlessNear(unit, new Vector3(3f, 0f, 0f), 1f);

            Assert.AreEqual(new Vector3(3f, 0f, 0f), unit.FakeOrders.LastTarget);
        }
    }
}
