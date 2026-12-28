using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Scenarios.Tutorial;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class PharmacyTutorialTests
    {
        private const float OptionalSeconds = 10f;

        private FakeTutorialFacts _facts;
        private PharmacyTutorial _tutorial;

        [SetUp]
        public void SetUp()
        {
            _facts = new FakeTutorialFacts();
            _tutorial = new PharmacyTutorial(_facts, new TutorialSettings().WithOptionalHints(OptionalSeconds));
        }

        [Test]
        public void AHintGoesOnceThePlayerHasDoneWhatItSays()
        {
            StringAssert.Contains("Right-click the floor", HintFor(PharmacyMilestone.LightFound));
            _facts.HasWalked = true;
            StringAssert.Contains("camera", HintFor(PharmacyMilestone.LightFound));
            _facts.HasMovedCamera = true;
            StringAssert.Contains("flashlight", HintFor(PharmacyMilestone.LightFound));
        }

        [Test]
        public void WhatWasDoneBeforeItsTurnIsNotExplained()
        {
            _facts.HasPeeked = true;
            HintFor(PharmacyMilestone.LightFound);
            _facts.HasPeeked = false;
            _facts.HasDarkened = true;
            StringAssert.Contains("Ctrl", HintFor(PharmacyMilestone.BandageFound));
        }

        [Test]
        public void WhatThePlayerLeavesAloneMakesWayForTheNextHint()
        {
            StringAssert.Contains("press V", HintFor(PharmacyMilestone.BandageFound));
            _tutorial.Tick(PharmacyMilestone.BandageFound, OptionalSeconds);
            StringAssert.Contains("Press L", HintFor(PharmacyMilestone.BandageFound));
            _facts.HasDarkened = true;
            StringAssert.Contains("Ctrl", HintFor(PharmacyMilestone.BandageFound));
        }

        [Test]
        public void TheWayToTheBandagesEndsAtTheWhiteCase()
        {
            _facts.HasPeeked = _facts.HasDarkened = _facts.HasSneaked = _facts.HasThrown = true;
            StringAssert.Contains("white first-aid case", HintFor(PharmacyMilestone.BandageFound));
        }

        [Test]
        public void ABodyComesUpAtAnyTimeAndOnlyWhileItMatters()
        {
            string before = HintFor(PharmacyMilestone.MedicineTaken);
            _facts.CanCarryBody = true;
            StringAssert.Contains("Carry body", HintFor(PharmacyMilestone.MedicineTaken));
            _facts.CanCarryBody = false;
            _facts.IsCarryingBody = true;
            StringAssert.Contains("Hide in cupboard", HintFor(PharmacyMilestone.MedicineTaken));
            _facts.IsCarryingBody = false;
            Assert.AreEqual(before, HintFor(PharmacyMilestone.MedicineTaken));
        }

        [Test]
        public void SomeoneBeingHuntedIsToldToRun()
        {
            _facts.IsHunted = true;
            StringAssert.Contains("run", HintFor(PharmacyMilestone.KnifeFound));
            _facts.IsHunted = false;
            StringAssert.DoesNotContain("on to you", HintFor(PharmacyMilestone.KnifeFound));
        }

        [Test]
        public void OnceTheStoreroomIsOpenTheHintTellsWhereTheMedicineIs()
        {
            StringAssert.Contains("key", HintFor(PharmacyMilestone.MedicineTaken));
            _facts.IsStoreroomOpen = true;
            StringAssert.Contains("under a light", HintFor(PharmacyMilestone.MedicineTaken));
        }

        [Test]
        public void TheScavengersAnswersAreExplainedDuringTheTalk()
        {
            _facts.IsTalking = true;
            StringAssert.Contains("Trust", HintFor(PharmacyMilestone.MedicineTaken));
        }

        [Test]
        public void SomeoneWhoLeavesUnpreparedIsToldAboutThePatrols()
        {
            _facts.HasLeftHouse = true;
            StringAssert.Contains("patrol", HintFor(PharmacyMilestone.CanalCrossed));
            _tutorial.Tick(PharmacyMilestone.CanalCrossed, OptionalSeconds);
            StringAssert.Contains("rowing boat", HintFor(PharmacyMilestone.CanalCrossed));
        }

        [Test]
        public void EveryGoalHasSomethingToTeach_AndNothingIsLeftAtTheEnd()
        {
            foreach (PharmacyMilestone goal in Enum.GetValues(typeof(PharmacyMilestone)).Cast<PharmacyMilestone>())
            {
                Assert.IsNotEmpty(HintFor(goal), goal.ToString());
            }

            _tutorial.Tick(null, 0f);
            Assert.IsEmpty(_tutorial.Text);
        }

        [Test]
        public void TheReportOnlyHasHintsWithATutorial()
        {
            var report = new PharmacyReport(new PharmacyRun(new PharmacySettings()));
            Assert.IsEmpty(report.HintText);

            HintFor(PharmacyMilestone.LightFound);
            Assert.AreEqual(_tutorial.Text, report.WithTutorial(_tutorial).HintText);
        }

        [TestCase(0f, 64f, "65 m north")]
        [TestCase(40f, 0f, "40 m east")]
        [TestCase(-30f, -30f, "40 m south-west")]
        [TestCase(-1f, 40f, "40 m north")]
        public void DirectionsGoByTheCompass(float east, float north, string expected)
        {
            Assert.AreEqual(expected, CompassDirection.Describe(Vector3.Zero, new Vector3(east, 0f, north)));
        }

        private string HintFor(PharmacyMilestone goal)
        {
            _tutorial.Tick(goal, 0f);
            return _tutorial.Text;
        }
    }
}
