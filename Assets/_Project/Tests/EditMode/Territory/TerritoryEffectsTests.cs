using System;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Income;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Territory
{
    public sealed class TerritoryEffectsTests
    {
        private const float Tolerance = 0.0001f;
        private const float DamageMultiplier = 0.6f;
        private const float SightMetres = 7f;
        private const float IsolatedIncome = 0.25f;

        private TerritoryTestTown _town;
        private TerritoryEffects _effects;

        [SetUp]
        public void SetUp()
        {
            _town = new TerritoryTestTown();
            TerritorySettings settings = new TerritorySettings()
                .WithFullBlockBonus(DamageMultiplier, SightMetres)
                .WithIsolatedIncome(IsolatedIncome)
                .WithLocationIncome(0f, 1f);
            var perks = new LandmarkPerks(new LandmarkHoldings(_town.Ledger), settings.Landmarks);
            _effects = new TerritoryEffects(_town.Map, settings, perks);
        }

        [Test]
        public void ProtectionFor_CutsDamageInAFullyOwnedBlock()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse house = _town.Claim(_town.Blue, _town.West2);

            Assert.AreEqual(DamageMultiplier, _effects.ProtectionFor(house).DamageMultiplier, Tolerance);
            Assert.AreEqual(1f, _effects.ProtectionFor(house).HitChanceMultiplier, Tolerance);
        }

        [Test]
        public void ProtectionFor_NoneOutsideAFullyOwnedBlock()
        {
            ClaimedHouse house = _town.Claim(_town.Blue, _town.West1);

            Assert.AreEqual(1f, _effects.ProtectionFor(house).DamageMultiplier, Tolerance);
        }

        [Test]
        public void HouseTarget_ShootersFaceTheBlockProtection()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse house = _town.Claim(_town.Blue, _town.West2);

            HouseTarget target = new HouseTarget(house, Team.Blue).WithProtection(_effects);

            Assert.AreEqual(DamageMultiplier, target.Protection.DamageMultiplier, Tolerance);
        }

        [Test]
        public void BonusFor_AddsSightInAFullyOwnedBlockOnly()
        {
            _town.Claim(_town.Blue, _town.West1);
            Assume.That(_effects.BonusFor(_town.West1).SightMetres, Is.EqualTo(0f));

            _town.Claim(_town.Blue, _town.West2);

            PositionBonus bonus = _effects.BonusFor(_town.West1);
            Assert.AreEqual(SightMetres, bonus.SightMetres, Tolerance);
            Assert.AreEqual(0f, bonus.RangeMetres, Tolerance);
        }

        [Test]
        public void BuildingBonusLink_PassesNothingUntilUsed()
        {
            _town.Claim(_town.Blue, _town.West1);
            _town.Claim(_town.Blue, _town.West2);
            var link = new BuildingBonusLink();
            Assume.That(link.BonusFor(_town.West1).SightMetres, Is.EqualTo(0f));

            link.Use(_effects);

            Assert.AreEqual(SightMetres, link.BonusFor(_town.West1).SightMetres, Tolerance);
        }

        [Test]
        public void IncomeMultiplierFor_IsolatedHousesEarnLess()
        {
            ClaimedHouse home = _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse far = _town.Claim(_town.Blue, _town.East);

            Assert.AreEqual(1f, _effects.IncomeMultiplierFor(home), Tolerance);
            Assert.AreEqual(IsolatedIncome, _effects.IncomeMultiplierFor(far), Tolerance);
        }

        [Test]
        public void HouseIncomeRate_AppliesTheModifier()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse far = _town.Claim(_town.Blue, _town.East);
            var plain = new HouseIncomeRate(HouseIncomeSettings.Default);
            HouseIncomeRate modified = new HouseIncomeRate(HouseIncomeSettings.Default).WithModifier(_effects);

            Assert.AreEqual(plain.MoneyPerSecond(far) * IsolatedIncome, modified.MoneyPerSecond(far), Tolerance);
        }

        [Test]
        public void FortificationShop_RefusesToUpgradeAnIsolatedHouse()
        {
            _town.Claim(_town.Blue, _town.West1);
            ClaimedHouse far = _town.Claim(_town.Blue, _town.East);
            var wallet = new Wallet();
            wallet.Deposit(100000);
            FortificationShop shop = new FortificationShop(wallet, FortificationTestHouse.Settings.Definitions).WithPermit(_effects);

            Assert.AreEqual(PurchaseResult.NotConnected, shop.Check(far, FortificationTestHouse.Settings.Definitions[0]));
        }

        [Test]
        public void FortificationShop_SellsForAConnectedHouse()
        {
            ClaimedHouse home = _town.Claim(_town.Blue, _town.West1);
            var wallet = new Wallet();
            wallet.Deposit(100000);
            FortificationShop shop = new FortificationShop(wallet, FortificationTestHouse.Settings.Definitions).WithPermit(_effects);

            Assert.AreNotEqual(PurchaseResult.NotConnected, shop.Check(home, FortificationTestHouse.Settings.Definitions[0]));
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        public void Settings_InvalidFraction_Throws(float value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerritorySettings().WithIsolatedIncome(value));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerritorySettings().WithFullBlockBonus(value, 1f));
        }

        [Test]
        public void Settings_NegativeDistances_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerritorySettings().WithBlockLinkGap(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerritorySettings().WithFullBlockBonus(0.5f, -1f));
        }
    }
}
