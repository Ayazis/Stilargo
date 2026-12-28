using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Interiors.Doors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    /// <summary>A soldier in and around the test house, its front door at x 1.5 and a window at x 5.5, both in the south wall.</summary>
    public sealed class WindowsOnTheWayTests
    {
        private static readonly Vector3 NearWindow = new Vector3(5.5f, 0f, 3f);
        private static readonly Vector3 InsideLanding = new Vector3(5.5f, 0f, 1f);
        private static readonly Vector3 OutsideLanding = new Vector3(5.5f, 0f, -1f);
        private static readonly Vector3 StreetByWindow = new Vector3(5.5f, 0f, -6f);

        private Door _front;
        private HouseWindow _window;
        private FakeWindowPassage _passage;
        private FakeSelectable _unit;
        private WindowsOnTheWay _way;

        [SetUp]
        public void SetUp()
        {
            HouseDoors doors = DoorTestKit.Doors(WindowTestKit.Doors());
            _front = DoorTestKit.Front(doors);
            _window = WindowTestKit.Window();
            _passage = new FakeWindowPassage(_window);
            _unit = new FakeSelectable(NearWindow);
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            combat.Carry(new SurvivorGear(new GearSettings()));
            var actions = new DoorActions(doors, new Dictionary<ISelectable, UnitCombat> { { _unit, combat } });
            var climbing = new WindowClimbing(actions, new WindowSettings(), window => _passage);
            InteriorLayout house = DoorTestKit.Layout();
            var windows = new HouseWindows();
            windows.Add(house, _window);
            var doorsOnTheWay = new DoorsOnTheWay(doors, point => 0, WalkMetres);
            _way = new WindowsOnTheWay(_unit, doorsOnTheWay, climbing, (windows, point => point.Z > 0f ? house : null));
        }

        [Test]
        public void SentOutsideTheSoldierLeavesByTheNearerWindow()
        {
            _unit.Orders.MoveTo(StreetByWindow);
            IShutWay shut = _way.FirstShutOnTheWay(NearWindow, StreetByWindow);
            Assert.AreEqual(InsideLanding, shut.StandPoint);
            Assert.IsFalse(shut.TryOpen(NearWindow), "Not at the window yet.");

            _unit.Position = InsideLanding;
            Assert.IsTrue(shut.TryOpen(InsideLanding));
            Assert.IsTrue(_passage.IsOpen);

            IShutWay climb = _way.FirstShutOnTheWay(InsideLanding, StreetByWindow);
            Assert.AreEqual(OutsideLanding, climb.StandPoint);
            Assert.IsFalse(climb.TryOpen(InsideLanding), "Still on this side.");

            _unit.Position = OutsideLanding;
            Assert.IsTrue(climb.TryOpen(OutsideLanding));
            Assert.IsNull(_way.FirstShutOnTheWay(OutsideLanding, StreetByWindow), "From here the way leads straight on.");
        }

        [Test]
        public void ADoorThatIsNearerIsUsedInstead()
        {
            var byDoor = new Vector3(1.5f, 0f, -3f);
            _unit.Position = DoorTestKit.Hall;
            IShutWay shut = _way.FirstShutOnTheWay(DoorTestKit.Hall, byDoor);
            Assert.IsTrue(shut.TryOpen(shut.StandPoint));
            Assert.IsFalse(_front.IsShut);
            Assert.IsFalse(_passage.IsOpen);
        }

        [Test]
        public void WithTheDoorBarricadedTheWindowIsTheWayOut_UnlessItIsBoardedUpToo()
        {
            _front.Barricade();
            var byDoor = new Vector3(1.5f, 0f, -3f);
            Assert.AreEqual(InsideLanding, _way.FirstShutOnTheWay(DoorTestKit.Hall, byDoor).StandPoint);

            _window.Barricade();
            Assert.IsNull(_way.FirstShutOnTheWay(DoorTestKit.Hall, byDoor));
        }

        [Test]
        public void SentIntoAHouseTheSoldierClimbsInByTheNearerWindow()
        {
            _unit.Position = StreetByWindow;
            _unit.Orders.MoveTo(NearWindow);
            IShutWay shut = _way.FirstShutOnTheWay(StreetByWindow, NearWindow);
            Assert.AreEqual(OutsideLanding, shut.StandPoint);

            _unit.Position = OutsideLanding;
            Assert.IsTrue(shut.TryOpen(OutsideLanding));
            Assert.IsTrue(_passage.IsOpen);
            Assert.AreEqual(InsideLanding, _way.FirstShutOnTheWay(OutsideLanding, NearWindow).StandPoint);
        }

        [Test]
        public void FromStreetToStreetAndWithinTheHouseNobodyClimbs()
        {
            _front.Barricade();
            Assert.IsNull(_way.FirstShutOnTheWay(StreetByWindow, DoorTestKit.Street));
            Assert.IsNull(_way.FirstShutOnTheWay(NearWindow, DoorTestKit.Hall));
        }

        // Straight lines within the house and within the street; only an open front door joins them.
        private float WalkMetres(Vector3 from, Vector3 to)
        {
            return from.Z > 0f == to.Z > 0f || !_front.IsShut ? Vector3.Distance(from, to) : float.PositiveInfinity;
        }
    }
}
