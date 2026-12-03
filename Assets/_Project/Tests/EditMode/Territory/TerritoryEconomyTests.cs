using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Economy;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Fortification;
using Stilargo.Tests.EditMode.Recruitment;

namespace Stilargo.Tests.EditMode.Territory
{
    public sealed class TerritoryEconomyTests
    {
        private const float Tolerance = 0.0001f;
        private const float BlockBonus = 0.1f;
        private const float CornerMultiplier = 1.5f;
        private const float ChurchIncome = 0.05f;
        private const float SchoolIncome = 0.06f;
        private const float TavernIncome = 0.07f;
        private const float ChurchSight = 4f;
        private const float SchoolExperience = 1.5f;
        private const float TavernCost = 0.5f;

        private TerritoryTestTown _town;
        private TerritorySettings _settings;
        private LandmarkPerks _perks;
        private TerritoryEffects _effects;

        [SetUp]
        public void SetUp()
        {
            _town = new TerritoryTestTown();
            _settings = new TerritorySettings()
                .WithLocationIncome(BlockBonus, CornerMultiplier)
                .WithFullBlockBonus(1f, 0f)
                .WithLandmarks(new LandmarkSettings()
                    .WithIncomeBonuses(ChurchIncome, SchoolIncome, TavernIncome)
                    .WithPerks(ChurchSight, SchoolExperience, TavernCost));
            _perks = new LandmarkPerks(new LandmarkHoldings(_town.Ledger), _settings.Landmarks);
            _effects = new TerritoryEffects(_town.Map, _settings, _perks);
        }

        [Test]
        public void IsOnCorner_OnlyBuildingsThatFillABlockCorner()
        {
            GarrisonBuilding corner = Building(0, 0, PlotUse.House);
            GarrisonBuilding middle = Building(2, 0, PlotUse.House);
            GarrisonBuilding farm = Building(40, 40, PlotUse.House);
            var wideBlock = new List<GridRect> { new GridRect(new GridPosition(0, 0), 6, 4) };
            var blocks = new TerritoryBlocks(wideBlock, new[] { corner, middle, farm }, 0);

            Assert.IsTrue(blocks.IsOnCorner(corner));
            Assert.IsFalse(blocks.IsOnCorner(middle));
            Assert.IsFalse(blocks.IsOnCorner(farm));
        }

        [Test]
        public void IncomeMultiplierFor_CornerBuildingsEarnMore()
        {
            ClaimedHouse home = _town.Claim(_town.Blue, _town.West1);

            Assert.AreEqual(CornerMultiplier, _effects.IncomeMultiplierFor(home), Tolerance);
        }

        [Test]
        public void IncomeMultiplierFor_AFullyOwnedBlockEarnsItsBonus()
        {
            ClaimedHouse home = _town.Claim(_town.Blue, _town.West1);
            _town.Claim(_town.Blue, _town.West2);

            Assert.AreEqual(CornerMultiplier * (1f + BlockBonus), _effects.IncomeMultiplierFor(home), Tolerance);
        }

        [Test]
        public void IncomeMultiplierFor_EveryHeldLandmarkRaisesAllTheTeamsHouses()
        {
            _town.Claim(_town.Blue, _town.Middle);
            ClaimedHouse farm = _town.Claim(_town.Blue, _town.Farm);
            Assume.That(_effects.IncomeMultiplierFor(farm), Is.EqualTo(_settings.IsolatedIncomeMultiplier).Within(Tolerance));

            _town.Claim(_town.Blue, _town.North);

            Assert.AreEqual(_settings.IsolatedIncomeMultiplier * (1f + ChurchIncome), _effects.IncomeMultiplierFor(farm), Tolerance);
        }

        [Test]
        public void IncomeMultiplierFor_ALostLandmarkStopsPaying()
        {
            _town.Claim(_town.Blue, _town.Middle);
            ClaimedHouse church = _town.Claim(_town.Blue, _town.North);

            church.TakeDamage(church.MaxHealth);

            Assert.AreEqual(1f, _perks.IncomeMultiplierFor(Team.Blue), Tolerance);
        }

        [Test]
        public void BonusFor_TheChurchGivesEveryGarrisonOfItsTeamSight()
        {
            _town.Claim(_town.Blue, _town.Middle);
            _town.Claim(_town.Blue, _town.East);
            Assume.That(_effects.BonusFor(_town.East).SightMetres, Is.EqualTo(0f));

            _town.Claim(_town.Blue, _town.North);

            Assert.AreEqual(ChurchSight, _effects.BonusFor(_town.East).SightMetres, Tolerance);
        }

        [Test]
        public void BonusFor_TheOtherTeamsChurchGivesNothing()
        {
            _town.Claim(_town.Blue, _town.East);
            _town.Claim(_town.Red, _town.North);

            Assert.AreEqual(0f, _effects.BonusFor(_town.East).SightMetres, Tolerance);
        }

        [Test]
        public void Perks_SchoolAndTavernOnlyForTheTeamThatHoldsThem()
        {
            HouseLedger ledger = FortificationTestHouse.CreateLedger();
            var perks = new LandmarkPerks(new LandmarkHoldings(ledger), _settings.Landmarks);
            var red = new HouseClaim(Team.Red, ledger);
            red.TryClaim(Building(0, 0, PlotUse.School));
            red.TryClaim(Building(10, 0, PlotUse.Tavern));
            red.TryClaim(Building(20, 0, PlotUse.Tavern));

            Assert.AreEqual(SchoolExperience, perks.ExperienceMultiplierFor(Team.Red), Tolerance);
            Assert.AreEqual(TavernCost, perks.RecruitCostMultiplierFor(Team.Red), Tolerance);
            Assert.AreEqual(1f + SchoolIncome + (2f * TavernIncome), perks.IncomeMultiplierFor(Team.Red), Tolerance);
            Assert.AreEqual(1f, perks.ExperienceMultiplierFor(Team.Blue), Tolerance);
            Assert.AreEqual(1f, perks.RecruitCostMultiplierFor(Team.Blue), Tolerance);
        }

        [Test]
        public void SkillProgression_ScalesAwardsByTheSoldiersTeam()
        {
            var experience = new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 100, 200, 300 });
            SkillProgression progression = new SkillProgression(experience, 3).WithModifier(new FakeExperienceModifier(Team.Red, 1.5f));
            var red = new Soldier("Rosa", Team.Red, new SkillSet(3));
            var blue = new Soldier("Abel", Team.Blue, new SkillSet(3));

            progression.Award(red, Skill.Recon, 5);
            progression.Award(blue, Skill.Recon, 5);

            Assert.AreEqual(8, red.Skills.ExperienceOf(Skill.Recon));
            Assert.AreEqual(5, blue.Skills.ExperienceOf(Skill.Recon));
        }

        [Test]
        public void Barracks_ChargesTheModifiedPrice()
        {
            var wallet = new Wallet();
            wallet.Deposit(100);
            Barracks barracks = TestBarracks.Create(wallet, TestBarracks.SettingsWithCost(60), new FakeRecruitSpawner())
                .WithCostModifier(new FakeRecruitCost(0.5f));

            barracks.TryRecruit(RecruitOrder.Trained);

            Assert.AreEqual(30, barracks.CostOf(RecruitOrder.Trained));
            Assert.AreEqual(70, wallet.Balance);
        }

        [Test]
        public void TeamRecruitCost_FollowsTheTeamsTaverns()
        {
            var red = new TeamRecruitCost(_perks, Team.Red);
            Assume.That(red.CostMultiplier, Is.EqualTo(1f));

            _town.Red.TryClaim(Building(60, 60, PlotUse.Tavern));

            Assert.AreEqual(TavernCost, red.CostMultiplier, Tolerance);
        }

        [TestCase(0.9f)]
        [TestCase(float.NaN)]
        public void Settings_CornerMultiplierBelowOne_Throws(float value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerritorySettings().WithLocationIncome(0.1f, value));
        }

        [Test]
        public void Settings_InvalidLandmarkPerks_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LandmarkSettings().WithPerks(-1f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LandmarkSettings().WithPerks(1f, 0.5f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LandmarkSettings().WithPerks(1f, 1f, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LandmarkSettings().WithIncomeBonuses(-0.1f, 0f, 0f));
        }

        private static GarrisonBuilding Building(int x, int y, PlotUse use)
        {
            var plot = new Plot(new GridRect(new GridPosition(x, y), 2, 2), 1, use);
            return new GarrisonBuilding(plot, Array.Empty<GarrisonSlot>(), new Vector3(x + 1f, 0f, y - 1f));
        }

        private sealed class FakeExperienceModifier : IExperienceModifier
        {
            private readonly Team _team;
            private readonly float _multiplier;

            public FakeExperienceModifier(Team team, float multiplier)
            {
                _team = team;
                _multiplier = multiplier;
            }

            public float ExperienceMultiplierFor(Team team)
            {
                return team == _team ? _multiplier : 1f;
            }
        }

        private sealed class FakeRecruitCost : IRecruitCostModifier
        {
            public FakeRecruitCost(float multiplier)
            {
                CostMultiplier = multiplier;
            }

            public float CostMultiplier { get; }
        }
    }
}
