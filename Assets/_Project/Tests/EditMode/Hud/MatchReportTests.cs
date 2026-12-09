using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hill;
using Stilargo.Core.Hud;
using Stilargo.Core.Intel;
using Stilargo.Core.Match;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class MatchReportTests
    {
        private const int TownBuildings = 4;
        private const float TimeLimitSeconds = 60f;
        private const float HillRadius = 5f;

        private HouseClaim _claim;
        private HouseClaim _rivalClaim;
        private MatchClock _clock;
        private MatchReferee _referee;
        private FakeRivalPlan _rival;
        private MatchReport _report;

        [SetUp]
        public void SetUp()
        {
            _claim = FortificationTestHouse.CreateClaim(FortificationTestHouse.CreateDropOff());
            _rivalClaim = new HouseClaim(Team.Red, _claim.Ledger);
            _clock = new MatchClock(new MatchSettings().WithTimeLimit(TimeLimitSeconds));
            _referee = new MatchReferee(new TerritoryShare(_claim.Ledger, TownBuildings), _clock, _claim);
            var hill = new HillControl(new HillZone(Vector3.Zero, HillRadius), new HillSettings(0f, 0f, HillRadius));
            _rival = new FakeRivalPlan("Claiming a house");
            _report = new MatchReport(_referee, hill, _rival);
        }

        [Test]
        public void HillText_ForADisabledHill_IsEmpty()
        {
            var hill = new HillControl(new HillZone(Vector3.Zero, HillRadius), new HillSettings(0f, 0f, HillRadius).Disable());
            var report = new MatchReport(_referee, hill, _rival);

            Assert.IsEmpty(report.HillText());
        }

        [Test]
        public void TerritoryText_ShowsExactCountsWithoutIntel()
        {
            Claim(_claim, 2);
            Claim(_rivalClaim, 1);

            Assert.AreEqual("Territory: you 2 (50%) · rival 1 (25%) · of 4", _report.TerritoryText());
        }

        [Test]
        public void TerritoryText_WhileRunning_ShowsOnlyKnownRivalBuildings()
        {
            Claim(_claim, 1);
            List<GarrisonBuilding> rivalBuildings = Claim(_rivalClaim, 1);
            var intel = new OwnershipIntel(Team.Blue, new IntelSettings(), new FakeVisibilityQuery()).Track(_claim.Ledger, rivalBuildings);
            _report.WithOwnershipIntel(intel);

            Assert.AreEqual("Territory: you 1 (25%) · rival 0+ known · of 4", _report.TerritoryText());
        }

        [Test]
        public void TerritoryText_OnceDecided_ShowsExactCountsAndTheResult()
        {
            Claim(_claim, 2);
            Claim(_rivalClaim, 1);
            _report.WithOwnershipIntel(new OwnershipIntel(Team.Blue, new IntelSettings(), new FakeVisibilityQuery()));

            _clock.Tick(TimeLimitSeconds);
            _referee.Review(Alive());

            Assert.IsTrue(_report.IsDecided);
            Assert.AreEqual("Territory: you 2 (50%) · rival 1 (25%) · of 4", _report.TerritoryText());
            Assert.AreEqual("Time's up: most territory. You win!", _report.ResultText());
        }

        [Test]
        public void ResultText_WhileRunning_IsEmpty()
        {
            Assert.IsFalse(_report.IsDecided);
            Assert.AreEqual(string.Empty, _report.ResultText());
        }

        [Test]
        public void HillText_NobodyOnIt_IsFree()
        {
            Assert.AreEqual("Hill: free", _report.HillText());
        }

        [Test]
        public void PlanText_HiddenUnlessAiCommandsThePlayer()
        {
            var aiVsAi = new FakeAiVsAiToggle();
            _report.WithAiVsAi(aiVsAi, new FakeRivalPlan("Raiding"));
            Assume.That(_report.PlanText(), Is.Empty);

            aiVsAi.Toggle();

            Assert.AreEqual("Plans: you Raiding · rival Claiming a house", _report.PlanText());
        }

        [Test]
        public void PlanText_NoAiVsAi_IsEmpty()
        {
            Assert.AreEqual(string.Empty, _report.PlanText());
        }

        [Test]
        public void PlanText_DefeatedSide_IsWipedOut()
        {
            var aiVsAi = new FakeAiVsAiToggle();
            aiVsAi.Toggle();
            _report.WithAiVsAi(aiVsAi, new FakeRivalPlan("Raiding"));
            _rival.IsDefeated = true;

            Assert.AreEqual("Plans: you Raiding · rival " + MatchReport.DefeatedPlan, _report.PlanText());
        }

        [Test]
        public void NoMatchReport_IsInactiveAndEmpty()
        {
            var none = new NoMatchReport();

            Assert.IsFalse(none.IsActive);
            Assert.IsFalse(none.IsDecided);
            Assert.AreEqual(string.Empty, none.TerritoryText());
        }

        private static List<GarrisonBuilding> Claim(HouseClaim claim, int count)
        {
            var buildings = new List<GarrisonBuilding>();
            for (int index = 0; index < count; index++)
            {
                GarrisonBuilding building = FortificationTestHouse.CreateBuilding();
                if (!claim.TryClaim(building))
                {
                    throw new InvalidOperationException("The test expected the claim to succeed.");
                }

                buildings.Add(building);
            }

            return buildings;
        }

        private static IReadOnlyList<ICombatTarget> Alive()
        {
            return new ICombatTarget[] { new FakeCombatTarget(Vector3.Zero, 1f) };
        }
    }
}
