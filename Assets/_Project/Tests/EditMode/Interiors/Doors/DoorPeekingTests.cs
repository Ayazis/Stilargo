using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Fog;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorPeekingTests
    {
        private static readonly Vector3 AtInsideDoor = new Vector3(3.3f, 0f, 2.5f);
        private static readonly WorldPoint EastRoom = new WorldPoint(6.5f, 2.5f);
        private static readonly WorldPoint EastRoomCorner = new WorldPoint(4.5f, 5.5f);

        private Door _inside;
        private Door _front;
        private VisibilityGrid _fog;
        private FakeSelectable _unit;
        private UnitCombat _combat;
        private UnitSelection _selection;
        private DoorMenu _menu;
        private int _noises;

        [SetUp]
        public void SetUp()
        {
            DoorSettings settings = new DoorSettings().WithPeek(6f, 100f).WithPeekTurning(40f, 90f);
            HouseDoors doors = DoorTestKit.Doors(settings);
            _front = DoorTestKit.Front(doors);
            _inside = DoorTestKit.Inside(doors);
            _inside.TryClose();
            _fog = new VisibilityGrid(16, 16, 1f);
            _fog.UseInterior(new InteriorSight(DoorTestKit.Layout(), new StartHouseSettings().WithGrid(1f, 3.5f), new WorldPoint(0f, 0f))
                .WithDoors(doors));
            _unit = new FakeSelectable(AtInsideDoor);
            _combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            _combat.Carry(new SurvivorGear(new GearSettings()));
            var actions = new DoorActions(doors, new Dictionary<ISelectable, UnitCombat> { { _unit, _combat } });
            _noises = 0;
            actions.NoiseMade += (point, radius) => _noises++;
            _selection = new UnitSelection();
            _selection.Add(new[] { _unit });
            _menu = new DoorMenu(_selection, doors, actions).WithPeeking(new DoorPeeking(actions, settings, _fog));
        }

        private bool Sees(WorldPoint point)
        {
            _fog.Refresh();
            return _fog.IsVisible(point);
        }

        [Test]
        public void PeekingShowsTheRoomBehindTheShutDoorSilentlyAndOneWay()
        {
            Assert.IsFalse(Sees(EastRoom));
            _menu.TogglePeek(null);
            Assert.IsTrue(_menu.IsPeeking);
            Assert.IsTrue(Sees(EastRoom));
            Assert.IsTrue(_inside.IsShut);
            Assert.AreEqual(0, _noises);
            Assert.IsFalse(_fog.HasLineOfSight(EastRoom, new WorldPoint(3f, 2.5f), 1.7f), "Mutants don't see back through the door.");

            _menu.TogglePeek(null);
            Assert.IsFalse(_menu.IsPeeking);
            Assert.IsFalse(Sees(EastRoom));
        }

        [Test]
        public void PeekingWorksFromTheOtherSideToo()
        {
            var westRoom = new WorldPoint(1.5f, 2.5f);
            _unit.Position = new Vector3(4.7f, 0f, 2.5f);
            Assert.IsFalse(Sees(westRoom));
            _menu.TogglePeek(null);
            Assert.IsTrue(Sees(westRoom));
        }

        [Test]
        public void FromTheStreetThePeekShowsTheHall()
        {
            _unit.Position = new Vector3(1.5f, 0f, -0.7f);
            _menu.TogglePeek(null);
            Assert.IsTrue(Sees(new WorldPoint(1.5f, 3f)));
        }

        [TestCase(3f)]
        [TestCase(5f)]
        public void AShutDoorIsSeenFromBothSides(float soldierX)
        {
            _fog.Register(new StaticVisionSource(new WorldPoint(soldierX, 2.5f), 6f));
            _fog.Refresh();
            Assert.IsTrue(_inside.IsShut);
            Assert.IsTrue(_inside.Spot.IsSeen(point => _fog.IsVisible(new WorldPoint(point.X, point.Y, point.Z))));
        }

        [Test]
        public void ADoorWithBothFacesOutOfSightIsNotSeen()
        {
            Assert.IsFalse(_inside.Spot.IsSeen(point => false));
            Assert.IsTrue(_front.Spot.IsSeen(point => point.Z < 0f), "Its street face is enough.");
        }

        [Test]
        public void SteeringBringsTheRoomsCornerIntoView()
        {
            _menu.TogglePeek(_inside);
            Assert.IsFalse(Sees(EastRoomCorner));
            _menu.TickPeek(Vector2.UnitY, 1f);
            Assert.IsTrue(Sees(EastRoomCorner));
        }

        [Test]
        public void OutOfReachTheSoldierOnlyWalksToTheDoorPointedAt()
        {
            _menu.TogglePeek(_front);
            Assert.IsFalse(_menu.IsPeeking);
            Assert.AreEqual(1, _unit.FakeOrders.MoveTargets.Count);
            Assert.IsTrue(_front.IsShut);
        }

        [Test]
        public void TheSoldierFirstWalksToTheSpotJustInFrontOfTheDoor()
        {
            _unit.Position = new Vector3(2.5f, 0f, 2.5f);
            _menu.TogglePeek(_inside);
            Assert.IsFalse(_menu.IsPeeking);
            Assert.AreEqual(1, _unit.FakeOrders.MoveTargets.Count);
            Assert.AreEqual(3.3f, _unit.FakeOrders.MoveTargets[0].X, 0.001f);

            _menu.TickPeek(Vector2.Zero, 0.1f);
            Assert.IsFalse(_menu.IsPeeking, "Still walking.");

            _unit.Position = _unit.FakeOrders.MoveTargets[0];
            _unit.FakeOrders.MoveTargets.Clear();
            _menu.TickPeek(Vector2.Zero, 0.1f);
            Assert.IsTrue(_menu.IsPeeking);
        }

        [Test]
        public void PeekingKneelsTheSoldierAndPutsHimBackAsHeWas()
        {
            _menu.TogglePeek(_inside);
            Assert.AreEqual(Posture.Crouched, _combat.Movement.Current);
            _menu.TogglePeek(_inside);
            Assert.AreEqual(Posture.Standing, _combat.Movement.Current);
        }

        [Test]
        public void StandingUpEndsThePeekAndLyingDownIsLeftAlone()
        {
            _menu.TogglePeek(_inside);
            _combat.Movement.Choose(Posture.Prone);
            AssertEnded();
            Assert.AreEqual(Posture.Prone, _combat.Movement.Current);
        }

        [Test]
        public void AMoveOrderEndsThePeek()
        {
            _menu.TogglePeek(_inside);
            _unit.Orders.MoveTo(DoorTestKit.Hall);
            AssertEnded();
        }

        [Test]
        public void OpeningTheDoorEndsThePeek()
        {
            _menu.TogglePeek(_inside);
            _menu.Use(_inside);
            AssertEnded();
        }

        [Test]
        public void DeselectingTheSoldierEndsThePeek()
        {
            _menu.TogglePeek(_inside);
            _selection.Remove(_unit);
            AssertEnded();
        }

        [Test]
        public void AnOpenDoorHasNothingToPeekPast()
        {
            _inside.TryOpen();
            Assert.IsEmpty(_menu.PeekText(_inside));
            _menu.TogglePeek(_inside);
            Assert.IsFalse(_menu.IsPeeking);
        }

        [Test]
        public void TheDoorsHintNamesTheKeyAndTheSteering()
        {
            var interaction = new DoorInteraction(_menu, _inside);
            StringAssert.Contains("V · Peek", interaction.ClickText);
            _menu.TogglePeek(_inside);
            StringAssert.Contains("WASD", interaction.ClickText);
        }

        private void AssertEnded()
        {
            _menu.TickPeek(Vector2.Zero, 0.1f);
            Assert.IsFalse(_menu.IsPeeking);
        }
    }
}
