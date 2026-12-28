using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Boats;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Hud;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Boats
{
    public sealed class BoatCrossingTests
    {
        private static readonly Vector3 Home = new Vector3(5f, 0f, 60f);

        private FakeBoat _boat;
        private BoatCrossing _crossing;
        private FakeSelectable _first;
        private FakeSelectable _second;

        [SetUp]
        public void SetUp()
        {
            _boat = new FakeBoat();
            _crossing = new BoatCrossing(_boat);
            _first = new FakeSelectable(Home);
            _second = new FakeSelectable(Home);
        }

        [Test]
        public void TheSoldierWalksToTheLandingAndThenCrosses()
        {
            _crossing.Board(new[] { _first });
            _crossing.Tick();
            Assert.AreEqual(FakeBoat.NorthLanding, _first.FakeOrders.MoveTargets.Single());
            Assert.AreEqual(0, _boat.ExpectedCount, "Still walking.");

            Arrive(_first, FakeBoat.NorthLanding);
            Assert.AreEqual(FakeBoat.SouthLanding, _first.FakeOrders.MoveTargets.Last());
            Assert.AreEqual(1, _boat.ExpectedCount);

            _first.Position = FakeBoat.SouthLanding;
            Assert.AreEqual(0, _boat.ExpectedCount, "Across, so the way closes.");
        }

        [Test]
        public void TheWayBackStartsAtTheOtherLanding()
        {
            _first.Position = new Vector3(0f, 0f, -40f);
            _crossing.Board(new[] { _first });
            Arrive(_first, FakeBoat.SouthLanding);
            Assert.AreEqual(FakeBoat.NorthLanding, _first.FakeOrders.MoveTargets.Last());
        }

        [Test]
        public void EveryoneSentTogetherLeavesTogether()
        {
            _crossing.Board(new[] { _first, _second });
            Arrive(_first, FakeBoat.NorthLanding);
            Assert.AreEqual(0, _boat.ExpectedCount, "One is still on the way.");

            Arrive(_second, FakeBoat.NorthLanding);
            Assert.AreEqual(2, _boat.ExpectedCount);
        }

        [Test]
        public void NobodyIsSentToAPlaceSomeoneElseWaitsAt()
        {
            _crossing.Board(new[] { _first });
            _crossing.Board(new[] { _second });
            Vector3 second = _boat.WaitingPlace(CanalBank.North, 1);
            Assert.AreEqual(FakeBoat.NorthLanding, _first.FakeOrders.MoveTargets.Single());
            Assert.AreEqual(second, _second.FakeOrders.MoveTargets.Single());

            Arrive(_first, FakeBoat.NorthLanding);
            Arrive(_second, second);
            Assert.AreEqual(FakeBoat.SouthLanding, _first.FakeOrders.MoveTargets.Last());
            Assert.AreEqual(_boat.WaitingPlace(CanalBank.South, 1), _second.FakeOrders.MoveTargets.Last());
        }

        [Test]
        public void SomeoneJostledJustBesideTheirPlaceDoesNotKeepTheBoatWaiting()
        {
            _crossing.Board(new[] { _first, _second });
            _second.Position = _boat.WaitingPlace(CanalBank.North, 1) + new Vector3(0f, 0f, 0.4f);
            Arrive(_first, FakeBoat.NorthLanding);
            Assert.AreEqual(2, _boat.ExpectedCount);
        }

        [Test]
        public void APlaceIsFreeAgainOnceItsSoldierGoesElsewhere()
        {
            _crossing.Board(new[] { _first });
            _first.Orders.MoveTo(Home);
            _crossing.Tick();
            _crossing.Board(new[] { _second });
            Assert.AreEqual(FakeBoat.NorthLanding, _second.FakeOrders.MoveTargets.Single());
        }

        [Test]
        public void WaitingPlacesAreAllApart()
        {
            var places = Enumerable.Range(0, 2 * BoatTrip.MostRiders).Select(BoatGangway.WaitingPlace).ToList();
            Assert.AreEqual((0f, 0f), places[0]);
            for (int one = 0; one < places.Count; one++)
            {
                for (int other = 0; other < one; other++)
                {
                    var between = new Vector2(places[one].AsideMetres - places[other].AsideMetres, places[one].InlandMetres - places[other].InlandMetres);
                    Assert.GreaterOrEqual(between.Length(), BoatGangway.WaitingApartMetres - 0.001f);
                }
            }
        }

        [Test]
        public void NobodyWaitsForSomeoneSentElsewhere()
        {
            _crossing.Board(new[] { _first, _second });
            Arrive(_first, FakeBoat.NorthLanding);
            _second.Orders.MoveTo(Home);
            _crossing.Tick();
            Assert.AreEqual(1, _boat.ExpectedCount);
            Assert.AreEqual(Home, _second.FakeOrders.MoveTargets.Last());
        }

        [Test]
        public void SomeoneWhoGetsStuckOnTheWayStaysBehind()
        {
            _crossing.Board(new[] { _first });
            Arrive(_first, Home);
            Assert.AreEqual(0, _boat.ExpectedCount);
            Assert.AreEqual(1, _first.FakeOrders.MoveTargets.Count);
        }

        [Test]
        public void ANewOrderBeforeBoardingClosesTheWay()
        {
            _crossing.Board(new[] { _first });
            Arrive(_first, FakeBoat.NorthLanding);
            _first.Orders.MoveTo(Home);
            Assert.AreEqual(0, _boat.ExpectedCount);
        }

        [Test]
        public void ASecondClickDoesNotSendAPassengerBack()
        {
            _crossing.Board(new[] { _first });
            Arrive(_first, FakeBoat.NorthLanding);
            _crossing.Board(new[] { _first });
            Assert.AreEqual(FakeBoat.SouthLanding, _first.FakeOrders.MoveTargets.Last());
        }

        [Test]
        public void SomeoneRunningKeepsRunningToTheBoat()
        {
            _first.Orders.Jog();
            _crossing.Board(new[] { _first });
            Assert.IsTrue(_first.Orders.IsJogging);
        }

        [Test]
        public void ClickingTheBoatTakesTheSelectionUnlessItIsOnTheWater()
        {
            var selection = new UnitSelection();
            bool isKnown = false;
            var boat = new BoatInteraction(_crossing, selection, point => isKnown);
            Assert.IsFalse(boat.CanClick, "Nobody to send.");

            selection.Replace(new[] { _first });
            Assert.IsFalse(boat.IsAvailable, "The player hasn't found it yet.");
            isKnown = true;
            Assert.IsTrue(boat.IsAvailable);

            _boat.IsSailing = true;
            boat.Click();
            Assert.IsEmpty(_first.FakeOrders.MoveTargets);

            _boat.IsSailing = false;
            StringAssert.StartsWith("Row", boat.ClickText);
            _boat.Mooring = CanalBank.South;
            StringAssert.StartsWith("Fetch", boat.ClickText);
            boat.Click();
            Assert.AreEqual(FakeBoat.NorthLanding, _first.FakeOrders.MoveTargets.Single());
        }

        private void Arrive(FakeSelectable unit, Vector3 place)
        {
            unit.Position = place;
            unit.FakeOrders.Arrive();
            _crossing.Tick();
        }
    }
}
