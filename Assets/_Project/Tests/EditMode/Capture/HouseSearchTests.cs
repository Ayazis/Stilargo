using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Economy;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Capture
{
    public sealed class HouseSearchTests
    {
        private FakeSelectable _unit;
        private UnitCombat _combat;
        private Wallet _wallet;
        private InteriorRoom _hall;
        private InteriorRoom _bedroom;
        private InteriorRoom _occupied;
        private HouseSearch _house;
        private UnitSelection _selection;
        private RoomSearchMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _hall = new InteriorRoom(new RoomKind("Hall", "Hall").WithSearchTime(0.5f));
            _bedroom = new InteriorRoom(new RoomKind("Bedroom", "Bedroom").WithLoot(1f, 2f));
            var building = new BuildingInterior(new[]
            {
                new InteriorFloor(new FloorLabel(FloorKind.Ground, "Ground"), new[] { _hall }, Array.Empty<GarrisonSlot>()),
                new InteriorFloor(new FloorLabel(FloorKind.Upper, "Floor 1"), new[] { _bedroom }, Array.Empty<GarrisonSlot>())
            });
            _unit = new FakeSelectable(Vector3.Zero);
            _selection = new UnitSelection();
            _selection.Add(new[] { _unit });
            _combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            _combat.Disarm();
            _wallet = new Wallet();
            _occupied = _hall;
            var capture = new CaptureSettings().WithSearch(4f, 0f, 1).WithLoot(1f, 10, 10);
            var units = new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } };
            _house = new HouseSearch(building, capture, new FakeRandomSource(0.5f))
                .WithRifles(new StartHouseSettings().WithRifleChance(0.1f))
                .Watch(units, unit => _occupied, _wallet);
            _menu = new RoomSearchMenu(_selection, _house);
        }

        [Test]
        public void StandingInTheRoomRequiresAnExplicitOrder()
        {
            _house.Tick(20f);
            Assert.AreEqual(0, _house.RoomsSearched);
            Assert.IsTrue(_menu.CanSearch);
            Assert.AreEqual(2f, _menu.Room.SecondsLeft);
        }

        [Test]
        public void UpstairsFirst_PaysTheRoomKindOnceAndCountsOnlyThatFloor()
        {
            _occupied = _bedroom;
            _menu.Search();
            _house.Tick(2f);
            Assert.AreEqual(0.5f, _menu.Room.Fraction);
            Assert.IsFalse(_menu.CanSearch);
            Assert.AreEqual(0, _wallet.Balance);

            _house.Tick(10f);
            _menu.Search();
            _house.Tick(10f);
            Assert.AreEqual(20, _wallet.Balance);
            Assert.AreEqual(1, _house.RoomsSearched);
            Assert.AreEqual(1, _house.SearchedOn(_menu.Room.Floor));
            StringAssert.Contains("+$20", _menu.StatusText(_menu.Room));
            StringAssert.Contains("1/2", _menu.ProgressText(_menu.Room));
            Assert.IsFalse(_menu.CanSearch);

            _occupied = _hall;
            Assert.AreEqual(0, _house.SearchedOn(_menu.Room.Floor));
            Assert.IsTrue(_menu.CanSearch);
        }

        [Test]
        public void MovingPausesTheSearchUntilAnotherOrder()
        {
            _menu.Search();
            _house.Tick(1f);
            _unit.Orders.MoveTo(Vector3.UnitX);
            _house.Tick(3f);
            _menu.Search();
            Assert.IsFalse(_menu.Room.IsSearching);
            Assert.IsFalse(_menu.CanSearch);

            _unit.FakeOrders.MoveTargets.Clear();
            _house.Tick(5f);
            Assert.AreEqual(1f, _menu.Room.SecondsLeft);
            StringAssert.Contains("Resume", _menu.ButtonText(_menu.Room));
            _menu.Search();
            _house.Tick(1f);
            Assert.AreEqual(10, _wallet.Balance);
        }

        [Test]
        public void LeavingOrGoingDownStopsTheSearch()
        {
            _menu.Search();
            _occupied = null;
            _house.Tick(5f);
            Assert.IsNull(_menu.Room);
            Assert.IsFalse(_menu.CanSearch);
            _occupied = _hall;
            Assert.IsFalse(_menu.Room.IsSearching);
            Assert.AreEqual(0, _house.RoomsSearched);
        }

        [Test]
        public void ChangingSelectionDoesNotCancelAnOrderOrGiveItToSomeoneElse()
        {
            _menu.Search();
            _selection.Clear();
            _house.Tick(2f);
            Assert.IsNull(_menu.Room);
            Assert.AreEqual(10, _wallet.Balance);
            _selection.Add(new[] { _unit, new FakeSelectable(Vector3.Zero) });
            Assert.IsNull(_menu.Room);
        }

        [Test]
        public void SuccessfulRollArmsTheSurvivorImmediately()
        {
            _house.WithRifles(new StartHouseSettings().WithRifleChance(1f));
            _menu.Search();
            _house.Tick(2f);
            Assert.IsTrue(_combat.IsArmed);
            Assert.IsTrue(_menu.Room.FoundRifle);
            StringAssert.Contains("Rifle equipped", _menu.StatusText(_menu.Room));
            _occupied = _bedroom;
            _menu.Search();
            _house.Tick(4f);
            Assert.IsFalse(_menu.Room.FoundRifle);
        }

        [Test]
        public void StartingRoomPaysCashAndEquipsARifleDespiteFailedRifleRoll()
        {
            _house.StockStartingRoom(_hall);
            StringAssert.Contains("equip a rifle", _menu.StatusText(_menu.Room));
            _menu.Search();
            _house.Tick(2f);
            _menu.Search();
            _house.Tick(2f);

            Assert.IsTrue(_combat.IsArmed);
            Assert.AreEqual(10, _wallet.Balance);
            StringAssert.Contains("Rifle equipped", _menu.StatusText(_menu.Room));
        }

        [Test]
        public void FailedRollsStillGiveAnUnarmedSurvivorARifleInTheLastRoom()
        {
            _menu.Search();
            _house.Tick(2f);
            Assert.IsFalse(_combat.IsArmed);
            _occupied = _bedroom;
            _menu.Search();
            _house.Tick(4f);
            Assert.IsTrue(_combat.IsArmed);
            Assert.IsTrue(_menu.Room.FoundRifle);
            Assert.AreEqual(_house.RoomCount, _house.RoomsSearched);
        }

        [Test]
        public void TickRejectsInvalidTime()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _house.Tick(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => _house.Tick(-1f));
        }

        [Test]
        public void RifleChanceMustBeAProbability()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRifleChance(1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRifleChance(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRifleChance(float.NaN));
        }
    }
}
