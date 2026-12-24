using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Tests.EditMode.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    /// <summary>The house has a front door at x 1.5 and, unless a test says otherwise, windows at x 5.5 and 7.5.</summary>
    public sealed class BreakInTests
    {
        private static readonly Vector3 Inside = new Vector3(2f, 0f, 4f);
        private static readonly Vector3 Street = new Vector3(5.5f, 0f, -10f);

        private DoorSettings _settings;
        private HouseDoors _doors;
        private HouseWindow _near;
        private HouseWindow _far;
        private WaysIn _ways;
        private WindowSettings _windowSettings;

        [SetUp]
        public void SetUp()
        {
            _settings = WindowTestKit.Doors();
            _windowSettings = new WindowSettings().WithStrength(20f, 60f).WithDetours(3f, 5f);
            InteriorLayout house = DoorTestKit.Layout();
            _doors = new HouseDoors(house, _settings.WithEntranceCloseDelay(0f), Spot);
            _near = WindowTestKit.Window(5f, _windowSettings, _settings);
            _far = WindowTestKit.Window(7f, _windowSettings, _settings);
            var windows = new HouseWindows();
            windows.Add(house, _near);
            windows.Add(house, _far);
            _ways = new WaysIn(_doors, windows, point => IsInside(point) ? house : null);
        }

        [Test]
        public void AClimberHeadsForTheNearestWayIn()
        {
            BreakIn climber = Climber();
            Assert.IsTrue(climber.Tick(Besieging(Street), 0f));
            Assert.AreSame(_near, climber.Target);
            Assert.Less(climber.Destination.Z, 0f, "In front of it, on the street.");

            BreakIn atDoor = Climber();
            atDoor.Tick(Besieging(new Vector3(1.5f, 0f, -10f)), 0f);
            Assert.AreSame(Front, atDoor.Target);
        }

        [Test]
        public void TheOthersKeepToTheDoors()
        {
            BreakIn breakIn = new BreakIn(_ways, _ways.DoorsInto, _windowSettings).Walking(_doors, Walk);
            breakIn.Tick(Besieging(Street), 0f);
            Assert.AreSame(Front, breakIn.Target);
        }

        [Test]
        public void ACrowdSpreadsOut_AndLeavingMakesRoomAgain()
        {
            BreakIn first = Climber();
            BreakIn second = Climber();
            first.Tick(Besieging(Street), 0f);
            second.Tick(Besieging(Street), 0f);
            Assert.AreSame(_far, second.Target);
            Assert.AreEqual(1, _ways.CrowdAt(_near));

            first.GiveUp();
            second.Tick(Besieging(Street), 1f);
            Assert.AreSame(_near, second.Target);
        }

        [Test]
        public void PlanksAreNoticedOnlyUpClose_AndThenAnOpenWindowNearbyIsBetter()
        {
            _near.Barricade();
            BreakIn climber = Climber();
            climber.Tick(Besieging(Street), 0f);
            Assert.AreSame(_near, climber.Target);

            climber.Tick(Besieging(new Vector3(5.5f, 0f, -1f)), 1f);
            Assert.AreSame(_far, climber.Target);
            climber.Tick(Besieging(new Vector3(6.4f, 0f, -1f)), 1f);
            Assert.AreSame(_far, climber.Target, "It doesn't turn back halfway.");
        }

        [Test]
        public void PlanksAreNotIgnored_WhenEverythingElseIsFurtherThanTheDetour()
        {
            _near.Barricade();
            _far.Barricade();
            BreakIn climber = Climber();
            climber.Tick(Besieging(new Vector3(6.5f, 0f, -1f)), 0f);
            Assert.IsInstanceOf<HouseWindow>(climber.Target);
            Assert.IsTrue(climber.Target.IsBarricaded);
        }

        [Test]
        public void ThroughAnOpenWindowItWalksOnInside()
        {
            _near.Bash(20f);
            BreakIn climber = Climber();
            climber.Tick(Besieging(new Vector3(5.5f, 0f, -1f)), 0f);
            Assert.AreSame(_near, climber.Target);
            Assert.Greater(climber.Destination.Z, 0f);
        }

        [Test]
        public void ABesiegerInsideGoesOnThroughTheShutDoors_AHunterDoesNot()
        {
            DoorTestKit.Inside(_doors).TryClose();
            var eastRoom = new Vector3(6f, 0f, 3f);
            BreakIn besieger = Climber();
            besieger.Tick(Besieging(eastRoom), 0f);
            Assert.AreSame(DoorTestKit.Inside(_doors), besieger.Target);
            Assert.Greater(besieger.Destination.X, 4f, "On its own side of the door.");

            BreakIn hunter = Climber();
            hunter.Tick(BasherState.Hunting(eastRoom, 0, Inside, true), 0f);
            Assert.IsNull(hunter.Target);
        }

        [Test]
        public void NothingToBreakInto_WhenTheHuntIsOverOrTheWayIsFree()
        {
            BreakIn climber = Climber();
            climber.Tick(Besieging(Street), 0f);
            Assert.IsTrue(climber.Tick(BasherState.Idle(Street, 0), 0f));
            Assert.IsNull(climber.Target);
            Assert.AreEqual(0, _ways.CrowdAt(_near));
            Assert.IsFalse(climber.Tick(BasherState.Idle(Street, 0), 0f));

            Front.TryOpen();
            climber.Tick(Besieging(Street), 1f);
            Assert.IsNull(climber.Target);
        }

        [Test]
        public void AClimberBashesTheWindowItPicked_AndNoOther()
        {
            BreakIn climber = Climber();
            var basher = new WindowBasher(_settings, climber);
            HouseWindow gave = null;
            basher.Gave += window => gave = window;
            BasherState atNear = Besieging(new Vector3(5.5f, 0f, -1f));
            basher.Tick(atNear, 1f);
            Assert.IsFalse(basher.IsBashing, "It hasn't picked one yet.");

            climber.Tick(atNear, 0f);
            basher.Tick(atNear, 1f);
            Assert.AreSame(_near, basher.Target);
            basher.Tick(atNear, 1f);
            basher.Tick(atNear, 1f);
            Assert.AreSame(_near, gave);
            Assert.AreEqual(1f, _far.HealthFraction);
        }

        private Door Front => DoorTestKit.Front(_doors);

        private BreakIn Climber()
        {
            return new BreakIn(_ways, _ways.DoorsAndWindowsInto, _windowSettings).Walking(_doors, Walk);
        }

        private static BasherState Besieging(Vector3 position)
        {
            return BasherState.Besieging(position, 0, Inside, true);
        }

        // Straight lines, blocked by the outer wall and by the shut doors.
        private float Walk(Vector3 from, Vector3 to)
        {
            bool isThroughFront = IsInside(from) != IsInside(to) && Front.IsShut;
            bool isThroughInside = IsInside(from) && IsInside(to) && from.X > 4f != to.X > 4f && DoorTestKit.Inside(_doors).IsShut;
            return isThroughFront || isThroughInside ? float.PositiveInfinity : Vector3.Distance(from, to);
        }

        private static bool IsInside(Vector3 point)
        {
            return point.Z > 0f;
        }

        private static DoorSpot Spot(WallPiece doorway, int floor)
        {
            return doorway.IsExterior ? new DoorSpot(new Vector3(1.5f, 0f, 0f), -Vector3.UnitZ) : new DoorSpot(new Vector3(4f, 0f, 2.5f), Vector3.UnitX);
        }
    }
}
