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
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Interiors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class HouseDirectionsTests
    {
        private FakeSelectable _unit;
        private WalkableInterior _interior;
        private InteriorRoom _room;
        private StairFlight _flight;
        private HouseSearch _search;
        private RoomSearchMenu _menu;

        [SetUp]
        public void SetUp()
        {
            InteriorSettings interiors = InteriorTestKit.Settings();
            InteriorLayout layout = new InteriorLayoutPlanner(new StartHouseSettings(), interiors).Plan(0);
            _interior = new WalkableInterior(layout, interiors.FloorNames);
            _flight = layout.Ground.StairsUp;
            _room = _interior.RoomAt(0, _flight.BottomLanding);
            _unit = new FakeSelectable(Vector3.Zero);
            var selection = new UnitSelection();
            selection.Add(new[] { _unit });
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            var units = new Dictionary<ISelectable, UnitCombat> { { _unit, combat } };
            _search = new HouseSearch(new CaptureSettings(), new FakeRandomSource(0.5f))
                .Stock(_interior, new StartHouseSettings(), Point)
                .Watch(units, unit => _room, new Wallet());
            _menu = new RoomSearchMenu(selection, _search).WithDirections(_interior, Point);
        }

        private static Vector3 Point(GridPosition cell, int level)
        {
            return new Vector3(cell.X, level, cell.Y) * StartHouseSettings.DefaultCellMetres;
        }

        [Test]
        public void FromAnotherRoomTheFirstClickWalksToTheNearLanding()
        {
            _room = _interior.Building.Floors[0].Rooms.First(other => other != _room);
            Assert.AreEqual("Go to stairs up", _menu.Up.Label);
            _menu.Go(_menu.Up);

            Assert.AreEqual(Point(_flight.BottomLanding, 0), _unit.FakeOrders.MoveTargets.Single());
            Assert.IsNull(_menu.Up);
        }

        [Test]
        public void FromTheLandingRoomBothDirectionsLeadToTheOppositeFloor()
        {
            Assert.NotNull(_room);
            Assert.IsNull(_menu.Down);
            Assert.AreEqual("Take stairs up", _menu.Up.Label);
            Assert.AreEqual(Point(_flight.TopLanding, 1), _menu.Up.Destination);

            _room = _interior.RoomAt(1, _flight.TopLanding);
            Assert.NotNull(_room);
            Assert.IsNull(_menu.Up);
            Assert.AreEqual("Take stairs down", _menu.Down.Label);
            Assert.AreEqual(Point(_flight.BottomLanding, 0), _menu.Down.Destination);
        }

        [Test]
        public void YouCanLeaveAContainerBehindWithoutSearchingTheRoom()
        {
            RoomRoute next = _menu.NextRoom;
            Assert.NotNull(next);
            Assert.AreNotEqual(Point(_interior.TargetOf(_room), 0), next.Destination);
            _menu.Go(next);
            Assert.AreEqual(next.Destination, _unit.FakeOrders.MoveTargets.Single());
            Assert.AreEqual(0, _search.RoomsSearched);
            Assert.IsTrue(_search.IsAvailable(_room));
        }

        [Test]
        public void NextRoomLeadsToUnsearchedWalkableCellsOnThisFloorUntilItIsClear()
        {
            InteriorFloor floor = _interior.Building.Floors[0];
            for (int count = 1; count <= floor.Rooms.Count; count++)
            {
                foreach (SearchContainer item in _menu.Room.Containers)
                {
                    _unit.Position = item.Approach;
                    _menu.Interact(item);
                }
                Assert.AreEqual(count, _search.SearchedOn(floor));
                if (count < floor.Rooms.Count)
                {
                    RoomRoute route = _menu.NextRoom;
                    Assert.NotNull(route);
                    Assert.AreEqual(0, route.Destination.Y);
                    StringAssert.Contains(floor.Name, route.Label);
                    Vector3 cell = route.Destination / StartHouseSettings.DefaultCellMetres;
                    GridPosition target = new GridPosition((int)cell.X, (int)cell.Z);
                    _room = _interior.RoomAt(0, target);
                    Assert.IsTrue(_menu.CanAct);
                }
            }

            Assert.IsNull(_menu.NextRoom);
            Assert.NotNull(_menu.Up);
        }
    }
}
