using System;
using NUnit.Framework;
using Stilargo.Core.Economy;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Recruitment
{
    public sealed class BarracksTests
    {
        private const int Cost = 50;
        private const float Cooldown = 5f;
        private const int Cap = 3;

        private Wallet _wallet;
        private FakeRecruitSpawner _spawner;
        private Barracks _barracks;

        [SetUp]
        public void SetUp()
        {
            _wallet = new Wallet();
            _spawner = new FakeRecruitSpawner();
            var settings = TestBarracks.SettingsWithCost(Cost).WithCooldown(Cooldown).WithMaxLivingUnits(Cap);
            _barracks = TestBarracks.Create(_wallet, settings, _spawner);
        }

        [Test]
        public void TryRecruit_Affordable_SpawnsAndCharges()
        {
            _wallet.Deposit(Cost + 1);
            int recruited = 0;
            _barracks.Recruited += _ => recruited++;

            Assert.AreEqual(RecruitResult.Recruited, _barracks.TryRecruit(RecruitOrder.Trained));

            Assert.AreEqual(1, _spawner.Spawned);
            Assert.AreEqual(1, _wallet.Balance);
            Assert.AreEqual(1, recruited);
        }

        [Test]
        public void TryRecruit_TooPoor_ChargesNothing()
        {
            _wallet.Deposit(Cost - 1);

            Assert.AreEqual(RecruitResult.CannotAfford, _barracks.TryRecruit(RecruitOrder.Trained));

            Assert.AreEqual(0, _spawner.Spawned);
            Assert.AreEqual(Cost - 1, _wallet.Balance);
        }

        [Test]
        public void TryRecruit_RightAfterAnother_CoolsDownFirst()
        {
            _wallet.Deposit(Cost * 2);
            _barracks.TryRecruit(RecruitOrder.Trained);

            Assert.AreEqual(RecruitResult.CoolingDown, _barracks.TryRecruit(RecruitOrder.Trained));
            _barracks.Tick(Cooldown);

            Assert.AreEqual(RecruitResult.Recruited, _barracks.TryRecruit(RecruitOrder.Trained));
            Assert.AreEqual(2, _spawner.Spawned);
        }

        [Test]
        public void TryRecruit_AtTheCap_Refuses()
        {
            _wallet.Deposit(Cost);
            _spawner.LivingUnits = Cap;

            Assert.AreEqual(RecruitResult.AtCapacity, _barracks.Check(RecruitOrder.Trained));
            Assert.AreEqual(RecruitResult.AtCapacity, _barracks.TryRecruit(RecruitOrder.Trained));
            Assert.AreEqual(Cost, _wallet.Balance);
        }

        [Test]
        public void Tick_NeverGoesBelowZero()
        {
            _barracks.Tick(100f);

            Assert.AreEqual(0f, _barracks.CooldownRemainingSeconds);
        }

        [Test]
        public void Tick_InvalidDelta_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _barracks.Tick(float.NaN));
        }

        [Test]
        public void Settings_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RecruitTierSettings.Uniform(0, new LevelRange(0, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelRange(3, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecruitSettings().WithCooldown(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecruitSettings().WithMaxLivingUnits(0));
        }

        [Test]
        public void CostOf_EachTierHasItsOwnPrice()
        {
            Barracks barracks = TestBarracks.Create(_wallet, new RecruitSettings(), _spawner);

            Assert.AreEqual(35, barracks.CostOf(RecruitOrder.Raw));
            Assert.AreEqual(60, barracks.CostOf(RecruitOrder.Trained));
            Assert.AreEqual(120, barracks.CostOf(RecruitOrder.Specialist(Skill.Medical)));
        }

        [Test]
        public void CostOf_ModifierScalesEveryTier()
        {
            Barracks barracks = TestBarracks.Create(_wallet, new RecruitSettings(), _spawner).WithCostModifier(new FakeRecruitCostModifier(0.5f));

            Assert.AreEqual(18, barracks.CostOf(RecruitOrder.Raw));
            Assert.AreEqual(30, barracks.CostOf(RecruitOrder.Trained));
            Assert.AreEqual(60, barracks.CostOf(RecruitOrder.Specialist(Skill.Recon)));
        }

        [Test]
        public void TryRecruit_SpecialistTooExpensive_RawStillAffordable()
        {
            Barracks barracks = TestBarracks.Create(_wallet, new RecruitSettings(), _spawner);
            _wallet.Deposit(100);

            Assert.AreEqual(RecruitResult.CannotAfford, barracks.Check(RecruitOrder.Specialist(Skill.Assault)));
            Assert.AreEqual(RecruitResult.Recruited, barracks.TryRecruit(RecruitOrder.Raw));
            Assert.AreEqual(65, _wallet.Balance);
        }

        [Test]
        public void TryRecruit_SetsTheTiersStartingSkills()
        {
            var settings = new RecruitSettings().WithCooldown(0f);
            Barracks barracks = TestBarracks.Create(_wallet, settings, _spawner);
            _wallet.Deposit(1000);
            Soldier recruited = null;
            barracks.Recruited += soldier => recruited = soldier;

            barracks.TryRecruit(RecruitOrder.Specialist(Skill.Marksmanship));

            Assert.AreSame(_spawner.LastSoldier, recruited);
            Assert.AreEqual(6, recruited.Skills.LevelOf(Skill.Marksmanship));
            Assert.AreEqual(1, recruited.Skills.LevelOf(Skill.Medical));
        }
    }
}
