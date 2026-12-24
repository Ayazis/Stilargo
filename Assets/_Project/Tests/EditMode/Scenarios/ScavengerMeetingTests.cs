using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Core.Scenarios;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class ScavengerMeetingTests
    {
        private ScavengerMeeting _meeting;
        private ScavengerTalk _talk;
        private SurvivorGear _gear;
        private List<ScavengerChoice> _decisions;

        [SetUp]
        public void SetUp()
        {
            _meeting = new ScavengerMeeting(new ScavengerSettings().WithTerms(2, 25f));
            _talk = new ScavengerTalk(_meeting);
            _gear = new SurvivorGear(new GearSettings());
            _decisions = new List<ScavengerChoice>();
            _meeting.Decided += _decisions.Add;
        }

        [Test]
        public void TheTalkIsOpenOnlyWhileASoldierIsNear()
        {
            Assert.IsFalse(_talk.IsOpen);
            _meeting.Approach(_gear);
            Assert.IsTrue(_talk.IsOpen);
            _meeting.Approach(null);
            Assert.IsFalse(_talk.IsOpen);
            _talk.Answer(ScavengerChoice.Trust);
            Assert.IsEmpty(_decisions);
        }

        [Test]
        public void TradingTakesSuppliesAndKeepsTheBandage()
        {
            _gear.TryPack(PackItem.Bandage);
            _meeting.Approach(_gear);
            Assert.IsFalse(_talk.CanAnswer(ScavengerChoice.Trade));

            _gear.TryPack(PackItem.Plank);
            _gear.TryPack(PackItem.Bottle);
            _talk.Answer(ScavengerChoice.Trade);

            Assert.AreEqual(1, _gear.Bandages);
            Assert.AreEqual(1, _gear.Packed);
            CollectionAssert.AreEqual(new[] { ScavengerChoice.Trade }, _decisions);
        }

        [Test]
        public void TakingThemDownNeedsTheKnife()
        {
            _meeting.Approach(_gear);
            Assert.IsFalse(_talk.CanAnswer(ScavengerChoice.TakeDown));
            _gear.TakeKnife();
            Assert.IsTrue(_talk.CanAnswer(ScavengerChoice.TakeDown));
        }

        [Test]
        public void TheFirstChoiceIsFinal()
        {
            _gear.TakeKnife();
            _meeting.Approach(_gear);
            _talk.Answer(ScavengerChoice.Trust);
            _talk.Answer(ScavengerChoice.TakeDown);

            CollectionAssert.AreEqual(new[] { ScavengerChoice.Trust }, _decisions);
            Assert.IsFalse(_talk.IsOpen);
        }

        [Test]
        public void TakingTheMedicineWithoutAWordMakesThemShoutOnce()
        {
            var shouts = new List<float>();
            _meeting.Shouted += shouts.Add;
            _meeting.MedicineTaken();
            _meeting.MedicineTaken();

            CollectionAssert.AreEqual(new[] { 25f }, shouts);
        }
    }
}
