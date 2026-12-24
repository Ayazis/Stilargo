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
    public sealed class PeekingTests
    {
        private static readonly Vector3 AtInsideDoor = new Vector3(3.3f, 0f, 2.5f);
        private static readonly WorldPoint EastRoom = new WorldPoint(6.5f, 2.5f);
        private static readonly WorldPoint EastRoomCorner = new WorldPoint(4.5f, 5.5f);

        private const float DoorWidthMetres = 1f;

        // The house's south-east corner.
        private readonly CornerPeek _corner = new CornerPeek(new Vector3(8f, 0f, 0f), -Vector3.UnitZ, Vector3.UnitX);

        private Door _inside;
        private Door _front;
        private VisibilityGrid _fog;
        private FakeSelectable _unit;
        private UnitCombat _combat;
        private UnitSelection _selection;
        private Peeking _peeking;
        private PeekMenu _peeks;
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
            _peeking = new Peeking(actions, settings, _fog);
            var places = new PeekPlaces();
            places.AddDoor(_front, DoorWidthMetres);
            places.AddDoor(_inside, DoorWidthMetres);
            places.Add(_corner);
            _peeks = new PeekMenu(_selection, _peeking, places);
            _menu = new DoorMenu(_selection, doors, actions).WithPeeking(_peeks);
        }

        private bool Sees(WorldPoint point)
        {
            _fog.Refresh();
            return _fog.IsVisible(point);
        }

        [Test]
        public void ThePeekerIsKnownOnlyWhilePeeking()
        {
            Assert.IsNull(_peeking.Peeker);

            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Assert.AreSame(_unit, _peeking.Peeker);

            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Assert.IsNull(_peeking.Peeker);
        }

        [Test]
        public void PeekingShowsTheRoomBehindTheShutDoorSilentlyAndOneWay()
        {
            Assert.IsFalse(Sees(EastRoom));
            _peeks.Toggle(null);
            Assert.IsTrue(_peeks.IsPeeking);
            Assert.IsTrue(Sees(EastRoom));
            Assert.IsTrue(_inside.IsShut);
            Assert.AreEqual(0, _noises);
            Assert.IsFalse(_fog.HasLineOfSight(EastRoom, new WorldPoint(3f, 2.5f), 1.7f), "Mutants don't see back through the door.");

            _peeks.Toggle(null);
            Assert.IsFalse(_peeks.IsPeeking);
            Assert.IsFalse(Sees(EastRoom));
        }

        [Test]
        public void PeekingWorksFromTheOtherSideToo()
        {
            var westRoom = new WorldPoint(1.5f, 2.5f);
            _unit.Position = new Vector3(4.7f, 0f, 2.5f);
            Assert.IsFalse(Sees(westRoom));
            _peeks.Toggle(null);
            Assert.IsTrue(Sees(westRoom));
        }

        [Test]
        public void FromTheStreetThePeekShowsTheHall()
        {
            _unit.Position = new Vector3(1.5f, 0f, -0.7f);
            _peeks.Toggle(null);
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
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Assert.IsFalse(Sees(EastRoomCorner));
            _peeks.Tick(new PeekLook(-40f, 0f, 0f));
            Assert.IsTrue(Sees(EastRoomCorner));
        }

        [Test]
        public void OutOfReachTheSoldierOnlyWalksToTheDoorPointedAt()
        {
            _peeks.Toggle(_menu.PeekPlaceOf(_front));
            Assert.IsFalse(_peeks.IsPeeking);
            Assert.AreEqual(1, _unit.FakeOrders.MoveTargets.Count);
            Assert.IsTrue(_front.IsShut);
        }

        [Test]
        public void TheSoldierFirstWalksToTheSpotJustInFrontOfTheDoor()
        {
            _unit.Position = new Vector3(2.5f, 0f, 2.5f);
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Assert.IsFalse(_peeks.IsPeeking);
            Assert.AreEqual(1, _unit.FakeOrders.MoveTargets.Count);
            Assert.AreEqual(3.3f, _unit.FakeOrders.MoveTargets[0].X, 0.001f);

            _peeks.Tick(default);
            Assert.IsFalse(_peeks.IsPeeking, "Still walking.");

            _unit.Position = _unit.FakeOrders.MoveTargets[0];
            _unit.FakeOrders.MoveTargets.Clear();
            _peeks.Tick(default);
            Assert.IsTrue(_peeks.IsPeeking);
        }

        [Test]
        public void PeekingKneelsTheSoldierAndPutsHimBackAsHeWas()
        {
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Assert.AreEqual(Posture.Crouched, _combat.Movement.Current);
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Assert.AreEqual(Posture.Standing, _combat.Movement.Current);
        }

        [Test]
        public void StandingUpEndsThePeekAndLyingDownIsLeftAlone()
        {
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            _combat.Movement.Choose(Posture.Prone);
            AssertEnded();
            Assert.AreEqual(Posture.Prone, _combat.Movement.Current);
        }

        [Test]
        public void AMoveOrderEndsThePeek()
        {
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            _unit.Orders.MoveTo(DoorTestKit.Hall);
            AssertEnded();
        }

        [Test]
        public void OpeningTheDoorEndsThePeek()
        {
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            _menu.Use(_inside);
            AssertEnded();
        }

        [Test]
        public void DeselectingTheSoldierEndsThePeek()
        {
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            _selection.Remove(_unit);
            AssertEnded();
        }

        [Test]
        public void AtAnOpenDoorTheSoldierKneelsBesideTheOpening()
        {
            _inside.TryOpen();
            StringAssert.Contains("Peek round the doorway", _menu.PeekText(_inside));
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Vector3 spot = _unit.FakeOrders.MoveTargets[0];
            Assert.Less(spot.X, 4f, "On the soldier's own side of the wall.");
            Assert.Greater(System.Math.Abs(spot.Z - 2.5f), DoorWidthMetres / 2f, "Out of the opening.");

            _unit.Position = spot;
            _unit.FakeOrders.Arrive();
            _peeks.Tick(default);
            Assert.IsTrue(_peeks.IsPeeking);
            Assert.IsTrue(Sees(EastRoom));
        }

        [Test]
        public void ShuttingTheDoorEndsAPeekRoundItsFrame()
        {
            _inside.TryOpen();
            _unit.Position = _menu.PeekPlaceOf(_inside).KneelingSpot(AtInsideDoor, 0.7f);
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            Assert.IsTrue(_peeks.IsPeeking);
            _inside.TryClose();
            AssertEnded();
        }

        [Test]
        public void RoundACornerTheOtherSideOfTheHouseComesIntoView()
        {
            var eastStreet = new WorldPoint(9.5f, 4.5f);
            _unit.Position = new Vector3(7.6f, 0f, -0.7f);
            Assert.IsFalse(Sees(eastStreet));
            _peeks.Toggle(null);
            Assert.AreSame(_corner, _peeks.Place);
            Assert.IsTrue(Sees(eastStreet));
        }

        [Test]
        public void ACornerIsPeekedRoundFromTheWallTheSoldierIsAt()
        {
            Vector3 fromSouth = _corner.KneelingSpot(new Vector3(6f, 0f, -1f), 0.7f);
            Assert.Less(fromSouth.X, 8f);
            Assert.Less(fromSouth.Z, 0f);
            Assert.Greater(_corner.AheadFrom(fromSouth).Z, 0f);

            Vector3 fromEast = _corner.KneelingSpot(new Vector3(9f, 0f, 2f), 0.7f);
            Assert.Greater(fromEast.X, 8f);
            Assert.Greater(fromEast.Z, 0f);
            Assert.Less(_corner.AheadFrom(fromEast).X, 0f);
        }

        [Test]
        public void TheDoorsHintNamesTheKeyAndTheSteering()
        {
            var interaction = new DoorInteraction(_menu, _inside);
            StringAssert.Contains("V · Peek", interaction.ClickText);
            _peeks.Toggle(_menu.PeekPlaceOf(_inside));
            StringAssert.Contains("A/D", interaction.ClickText);
        }

        private void AssertEnded()
        {
            _peeks.Tick(default);
            Assert.IsFalse(_peeks.IsPeeking);
        }
    }
}
