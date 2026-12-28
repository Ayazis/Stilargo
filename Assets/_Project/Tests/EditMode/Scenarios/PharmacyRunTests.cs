using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Core.Injuries;
using Stilargo.Core.Match;
using Stilargo.Core.Scenarios;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class PharmacyRunTests
    {
        private const float StageSeconds = 100f;

        private PharmacyRun _run;
        private List<MatchOutcome> _outcomes;

        [SetUp]
        public void SetUp()
        {
            _run = new PharmacyRun(new PharmacySettings()
                .WithCompanionDecline(StageSeconds)
                .WithSiege(new SiegeSettings().WithWaves(2, 3, 10f).WithHold(60f, 30f).Validated()));
            _outcomes = new List<MatchOutcome>();
            _run.Decided += _outcomes.Add;
        }

        [Test]
        public void GoalsFollowWhatTheSoldierFinds()
        {
            var gear = new SurvivorGear(new GearSettings());
            SoldierVitals vitals = HurtSoldier();

            _run.Notice(gear, vitals);
            Assert.AreEqual(PharmacyMilestone.LightFound, _run.Goal);

            gear.TakeFlashlight();
            _run.Notice(gear, vitals);
            Assert.AreEqual(PharmacyMilestone.BandageFound, _run.Goal);

            gear.TryPack(PackItem.Bandage);
            _run.Notice(gear, vitals);
            Assert.AreEqual(PharmacyMilestone.WoundTreated, _run.Goal);

            gear.TryBandage(vitals);
            _run.Notice(gear, vitals);
            Assert.AreEqual(PharmacyMilestone.KnifeFound, _run.Goal);

            gear.TakeKnife();
            _run.Notice(gear, vitals);
            Assert.AreEqual(PharmacyMilestone.CompanionFound, _run.Goal);
        }

        [Test]
        public void ASkippedStepIsNotAskedForAgain()
        {
            _run.Reach(PharmacyMilestone.CompanionFound);

            Assert.AreEqual(PharmacyMilestone.CanalCrossed, _run.Goal);
        }

        [Test]
        public void TheCompanionOnlyGetsWorseOnceFoundAndThenDies()
        {
            _run.Tick(1000f, 1, 0);
            Assert.AreEqual(CompanionStage.Weak, _run.Companion.Stage);

            _run.Reach(PharmacyMilestone.CompanionFound);
            _run.Tick(StageSeconds, 1, 0);
            Assert.AreEqual(CompanionStage.Feverish, _run.Companion.Stage);
            Assert.AreEqual(2f * StageSeconds, _run.Companion.SecondsToLive);

            _run.Tick(2f * StageSeconds, 1, 0);
            Assert.AreEqual(PharmacyEnding.CompanionDied, _run.Ending);
            CollectionAssert.AreEqual(new[] { MatchOutcome.Lost }, _outcomes);
        }

        [Test]
        public void AStableCompanionNeverGetsWorseAndShowsNoTime()
        {
            PharmacySettings settings = new PharmacySettings().WithCompanionDecline(StageSeconds);
            settings.IsCompanionStable = true;
            var run = new PharmacyRun(settings);
            run.Reach(PharmacyMilestone.CompanionFound);
            run.Tick(10f * StageSeconds, 1, 0);

            Assert.AreEqual(CompanionStage.Weak, run.Companion.Stage);
            Assert.IsFalse(run.IsDecided);
            Assert.AreEqual("Companion: weak", new PharmacyReport(run).StatusText);
        }

        [Test]
        public void GoingDownAloneLoses()
        {
            _run.Tick(0.1f, 0, 0);

            Assert.AreEqual(PharmacyEnding.EveryoneDown, _run.Ending);
            CollectionAssert.AreEqual(new[] { MatchOutcome.Lost }, _outcomes);
        }

        [Test]
        public void TheCompanionCannotBeTreatedWithoutMedicine()
        {
            _run.TreatCompanion();

            Assert.IsFalse(_run.Companion.IsTreated);
        }

        [Test]
        public void TreatingAndHoldingWins()
        {
            int sent = 0;
            _run.Siege.WaveSent += count => sent += count;
            _run.Reach(PharmacyMilestone.CompanionFound);
            _run.Reach(PharmacyMilestone.MedicineTaken);
            _run.Reach(PharmacyMilestone.HomeReached);
            Assert.AreEqual(3, sent);

            _run.TreatCompanion();
            _run.Tick(10f, 1, 3);
            Assert.AreEqual(6, sent);
            Assert.AreEqual(PharmacyMilestone.SiegeOver, _run.Goal);
            Assert.IsFalse(_run.IsDecided);

            _run.Tick(1f, 1, 0);
            Assert.AreEqual(PharmacyEnding.CompanionSaved, _run.Ending);
            CollectionAssert.AreEqual(new[] { MatchOutcome.Won }, _outcomes);
        }

        [Test]
        public void TheSiegeEndsWhenTheHouseHeldLongEnoughEvenWithAttackersLeft()
        {
            _run.Reach(PharmacyMilestone.HomeReached);
            _run.Tick(60f, 1, 6);

            Assert.IsTrue(_run.Siege.IsOver);
            Assert.IsFalse(_run.IsDecided);
            Assert.AreEqual(PharmacyMilestone.CompanionTreated, _run.Goal);
        }

        [Test]
        public void TheReportNamesTheGoalAndTheCompanionsTime()
        {
            var report = new PharmacyReport(_run);
            Assert.IsNotEmpty(report.GoalText);
            Assert.IsEmpty(report.StatusText);

            _run.Reach(PharmacyMilestone.CompanionFound);
            StringAssert.Contains("5:00", report.StatusText);

            _run.Tick(1f, 0, 0);
            Assert.IsTrue(report.IsDecided);
            Assert.IsEmpty(report.GoalText);
            StringAssert.Contains("lose", report.ResultText());
        }

        [Test]
        public void TheGoalSaysWhichWayToGo()
        {
            PharmacyReport report = new PharmacyReport(_run)
                .WithWay(PharmacyMilestone.CanalCrossed, "65 m south")
                .WithWay(PharmacyMilestone.CanalCrossedBack, "50 m north");
            StringAssert.DoesNotContain("65 m", report.GoalText);

            _run.Reach(PharmacyMilestone.CompanionFound);
            StringAssert.EndsWith("65 m south", report.GoalText);

            _run.Reach(PharmacyMilestone.CanalCrossed);
            Assert.AreEqual(PharmacyMilestone.PharmacyReached, _run.Goal);
            StringAssert.DoesNotContain("65 m", report.GoalText);

            _run.Reach(PharmacyMilestone.MedicineTaken);
            StringAssert.EndsWith("50 m north", report.GoalText);
        }

        [Test]
        public void SettingsRefuseAWaveAfterTheHold()
        {
            Assert.Throws<ArgumentException>(() => new SiegeSettings().WithWaves(3, 1, 30f).WithHold(60f, 30f).Validated());
        }

        private static SoldierVitals HurtSoldier()
        {
            var vitals = new SoldierVitals(250f, new InjurySettings(), new FakeRandomSource(0.5f));
            vitals.StartHurt(0.3f, InjurySite.Leg);
            return vitals;
        }
    }
}
