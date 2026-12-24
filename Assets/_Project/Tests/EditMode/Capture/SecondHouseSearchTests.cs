using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Economy;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Interiors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Capture
{
    /// <summary>One search over the start house and a one-storey pharmacy.</summary>
    public sealed class SecondHouseSearchTests
    {
        private static readonly HouseStock Stock = new HouseStock(2, 3, 1);

        private StartHouseSettings _pharmacySettings;
        private WalkableInterior _startHouse;
        private WalkableInterior _pharmacy;
        private HouseSearch _search;

        [SetUp]
        public void StockBothHouses()
        {
            InteriorSettings interiors = InteriorTestKit.Settings();
            _pharmacySettings = new StartHouseSettings().Copy().WithSize(24, 20, 1).WithRoomCells(8, 15);
            _startHouse = new WalkableInterior(new InteriorLayoutPlanner(new StartHouseSettings(), interiors).Plan(0), interiors.FloorNames);
            _pharmacy = new WalkableInterior(new InteriorLayoutPlanner(_pharmacySettings, interiors).Plan(3), interiors.FloorNames);
            _search = new HouseSearch(new CaptureSettings().WithLoot(1f, 10, 10), new SystemRandomSource(1))
                .Stock(_startHouse, new StartHouseSettings(), Point)
                .AlsoStock(_pharmacy, Stock, new ContainerPlacement(_pharmacySettings, FarPoint))
                .WithSupplies()
                .WithPlanks(new DoorSettings());
        }

        [Test]
        public void ThePharmacyHoldsItsOwnStockAndMoneyButNoWeapons()
        {
            List<SearchContainer> containers = PharmacyContainers();

            Assert.AreEqual(Stock.Bandages, containers.Count(item => item.Supplies.Pocket == PackItem.Bandage));
            Assert.AreEqual(Stock.Bottles, containers.Count(item => item.Supplies.Pocket == PackItem.Bottle));
            Assert.AreEqual(Stock.Planks, containers.Count(item => item.Supplies.Pocket == PackItem.Plank));
            Assert.IsFalse(containers.Any(item => item.Supplies.Knife || item.Supplies.Pistol || item.IsLocked));
        }

        [Test]
        public void TheKnifeStaysInTheStartHousesFirstDrawer()
        {
            RoomSearch first = _search.Rooms.Single(room => room.Containers.Any(item => item.Supplies.Knife));

            Assert.AreSame(_startHouse.StartingRoom, first.Room);
        }

        [Test]
        public void MoreStockThanContainers_IsRefused()
        {
            var search = new HouseSearch(new CaptureSettings(), new SystemRandomSource(1));
            var placement = new ContainerPlacement(_pharmacySettings, FarPoint);

            Assert.Throws<InvalidOperationException>(() => search.AlsoStock(_pharmacy, new HouseStock(500, 0, 0), placement));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HouseStock(-1, 0, 0));
        }

        [Test]
        public void ASoldierInThePharmacy_SearchesItsRoomsAndIsOfferedNoStairs()
        {
            var unit = new FakeSelectable(Vector3.Zero);
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            var wallet = new Wallet();
            InteriorRoom room = _pharmacy.Building.Floors[0].Rooms[2];
            _search.Watch(new Dictionary<ISelectable, UnitCombat> { { unit, combat } }, _ => room, wallet);
            var selection = new UnitSelection();
            selection.Add(new[] { unit });
            RoomSearchMenu menu = new RoomSearchMenu(selection, _search).WithDirections(_startHouse, Point).WithDirections(_pharmacy, FarPoint);
            Assert.AreEqual(3, menu.Room.Number);
            Assert.IsNull(menu.Up);
            Assert.IsNull(menu.Down);

            foreach (SearchContainer item in menu.Room.Containers)
            {
                unit.Position = item.Approach;
                menu.Interact(item);
            }

            Assert.AreEqual(10, wallet.Balance);
            Assert.IsFalse(_search.IsAvailable(room));
        }

        private List<SearchContainer> PharmacyContainers()
        {
            return _search.GroundRoomsOf(_pharmacy).SelectMany(room => room.Containers).ToList();
        }

        private static Vector3 Point(GridPosition cell, int level)
        {
            return new Vector3((cell.X + 0.5f) * 0.5f, level * 3.5f, (cell.Y + 0.5f) * 0.5f);
        }

        private static Vector3 FarPoint(GridPosition cell, int level)
        {
            return Point(cell, level) + new Vector3(100f, 0f, 0f);
        }
    }
}
