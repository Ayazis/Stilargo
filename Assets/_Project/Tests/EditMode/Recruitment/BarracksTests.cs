using System;
using NUnit.Framework;
using Stilargo.Core.Economy;
using Stilargo.Core.Recruitment;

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
            var settings = new RecruitSettings().WithCost(Cost).WithCooldown(Cooldown).WithMaxLivingUnits(Cap);
            _barracks = new Barracks(_wallet, settings, _spawner);
        }

        [Test]
        public void TryRecruit_Affordable_SpawnsAndCharges()
        {
            _wallet.Deposit(Cost + 1);
            int recruited = 0;
            _barracks.Recruited += () => recruited++;

            Assert.AreEqual(RecruitResult.Recruited, _barracks.TryRecruit());

            Assert.AreEqual(1, _spawner.Spawned);
            Assert.AreEqual(1, _wallet.Balance);
            Assert.AreEqual(1, recruited);
        }

        [Test]
        public void TryRecruit_TooPoor_ChargesNothing()
        {
            _wallet.Deposit(Cost - 1);

            Assert.AreEqual(RecruitResult.CannotAfford, _barracks.TryRecruit());

            Assert.AreEqual(0, _spawner.Spawned);
            Assert.AreEqual(Cost - 1, _wallet.Balance);
        }

        [Test]
        public void TryRecruit_RightAfterAnother_CoolsDownFirst()
        {
            _wallet.Deposit(Cost * 2);
            _barracks.TryRecruit();

            Assert.AreEqual(RecruitResult.CoolingDown, _barracks.TryRecruit());
            _barracks.Tick(Cooldown);

            Assert.AreEqual(RecruitResult.Recruited, _barracks.TryRecruit());
            Assert.AreEqual(2, _spawner.Spawned);
        }

        [Test]
        public void TryRecruit_AtTheCap_Refuses()
        {
            _wallet.Deposit(Cost);
            _spawner.LivingUnits = Cap;

            Assert.AreEqual(RecruitResult.AtCapacity, _barracks.Check());
            Assert.AreEqual(RecruitResult.AtCapacity, _barracks.TryRecruit());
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
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecruitSettings().WithCost(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecruitSettings().WithCooldown(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecruitSettings().WithMaxLivingUnits(0));
        }
    }
}
