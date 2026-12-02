using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Rival;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalRescueTests
    {
        private RivalTestWorld _test;
        private RivalRescue _rescue;
        private FakeRivalUnit _patient;
        private FakeRivalUnit _rescuer;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _rescue = new RivalRescue();
            _patient = _test.Units[0];
            _rescuer = _test.Units[1];
            _patient.Position = new Vector3(5f, 0f, 0f);
            _patient.IsAlive = false;
            _patient.IsDown = true;
        }

        [Test]
        public void Tick_SendsTheNearestFreeTeammateToTheDownedSoldier()
        {
            _rescue.Tick(_test.World);

            Assert.IsTrue(_test.Squad.IsOnDuty(_rescuer));
            Assert.IsFalse(_test.Squad.IsAvailable(_rescuer));
            Assert.AreEqual(_patient.Position, _rescuer.FakeOrders.LastTarget);
        }

        [Test]
        public void Tick_NextToThePatientWithAHome_PicksThemUpAndHeadsHome()
        {
            ClaimedHouse home = _test.ClaimRivalHouse();
            _rescue.Tick(_test.World);
            _rescuer.FakeRescuer.CanPickUp = true;

            _rescue.Tick(_test.World);
            _rescue.Tick(_test.World);

            Assert.IsTrue(_rescuer.FakeRescuer.IsCarrying);
            Assert.AreEqual(home.Position, _rescuer.FakeOrders.LastTarget);
        }

        [Test]
        public void Tick_WithoutAHome_StaysWithThePatientInsteadOfCarrying()
        {
            _rescue.Tick(_test.World);
            _rescuer.FakeRescuer.CanPickUp = true;

            _rescue.Tick(_test.World);

            Assert.IsFalse(_rescuer.FakeRescuer.IsCarrying);
        }

        [Test]
        public void Tick_OnceThePatientIsSaved_TheRescuerReturnsToTheSquad()
        {
            _rescue.Tick(_test.World);
            _patient.IsDown = false;
            _patient.IsAlive = true;

            _rescue.Tick(_test.World);

            Assert.IsTrue(_test.Squad.IsAvailable(_rescuer));
            Assert.AreEqual(0, _rescue.ActiveCount);
        }

        [Test]
        public void Tick_ASeriouslyInjuredTeammate_IsNotSent()
        {
            _rescuer.IsSeriouslyInjured = true;

            _rescue.Tick(_test.World);

            Assert.IsFalse(_test.Squad.IsOnDuty(_rescuer));
        }

        [Test]
        public void Tick_ATeammateTooFarAway_IsNotSent()
        {
            _rescuer.Position = new Vector3(_test.Settings.Tactics.RescueSearchRadiusMetres + 10f, 0f, 0f);

            _rescue.Tick(_test.World);

            Assert.IsFalse(_test.Squad.IsOnDuty(_rescuer));
        }

        [Test]
        public void WoundedRetreat_ASeriouslyInjuredRescuer_GivesUpAndWithdraws()
        {
            _rescue.Tick(_test.World);
            _rescuer.IsSeriouslyInjured = true;

            new RivalWoundedRetreat().Tick(_test.World);

            Assert.IsFalse(_test.Squad.IsOnDuty(_rescuer));
            Assert.IsTrue(_test.Squad.IsWithdrawn(_rescuer));
        }
    }
}
