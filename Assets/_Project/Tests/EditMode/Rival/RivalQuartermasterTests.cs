using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Income;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Rival;
using Stilargo.Tests.EditMode.Fortification;
using Stilargo.Tests.EditMode.Recruitment;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalQuartermasterTests
    {
        private RivalTestWorld _test;
        private FakeRecruitSpawner _spawner;
        private Barracks _barracks;
        private RivalQuartermaster _quartermaster;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _spawner = new FakeRecruitSpawner { LivingUnits = 2 };
            _barracks = TestBarracks.Create(_test.RivalWallet, TestBarracks.SettingsWithCost(50).WithCooldown(0f), _spawner);
            var shop = new FortificationShop(_test.RivalWallet, FortificationTestHouse.Settings.Definitions);
            var purse = new RivalPurse(_test.RivalWallet, shop, new HouseRepair(new HouseIncomeSettings(), _test.RivalWallet));
            _quartermaster = new RivalQuartermaster(purse, _barracks);
        }

        [Test]
        public void Spend_SquadBelowTarget_Recruits()
        {
            _test.RivalWallet.Deposit(50);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(1, _spawner.Spawned);
            Assert.AreEqual(0, _test.RivalWallet.Balance);
        }

        [Test]
        public void Spend_OnePurchasePerCall()
        {
            _test.RivalWallet.Deposit(1000);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(1, _spawner.Spawned);
            Assert.AreEqual(950, _test.RivalWallet.Balance);
        }

        [Test]
        public void Spend_SquadAtTarget_FortifiesTheBaseCheapestFirst()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            ClaimedHouse home = _test.ClaimRivalHouse();
            _test.RivalWallet.Deposit(1000);
            int cheapest = FortificationTestHouse.Settings.Definitions.Min(definition => definition.CostMoney);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(1, home.Slots.Count(slot => slot.IsFilled));
            Assert.AreEqual(1000 - cheapest, _test.RivalWallet.Balance);
            Assert.AreEqual(0, _spawner.Spawned);
        }

        [Test]
        public void Spend_KeepsTheReserve()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            ClaimedHouse home = _test.ClaimRivalHouse();
            int cheapest = FortificationTestHouse.Settings.Definitions.Min(definition => definition.CostMoney);
            _test.RivalWallet.Deposit(cheapest + _test.Settings.Economy.ReserveMoney - 1);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(0, home.Slots.Count(slot => slot.IsFilled));
        }

        [Test]
        public void Spend_RunDownHouse_IsRepairedBeforeFortifying()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            ClaimedHouse home = _test.ClaimRivalHouse();
            home.TakeDamage(home.MaxHealth * 0.8f);
            _test.RivalWallet.Deposit(100000);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(home.MaxHealth, home.CurrentHealth);
            Assert.AreEqual(0, home.Slots.Count(slot => slot.IsFilled));
        }

        [Test]
        public void Spend_SquadBelowTargetAndAHouseRunDown_RecruitsAndRepairs()
        {
            ClaimedHouse home = _test.ClaimRivalHouse();
            home.TakeDamage(home.MaxHealth * 0.8f);
            _test.RivalWallet.Deposit(100000);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(1, _spawner.Spawned);
            Assert.AreEqual(home.MaxHealth, home.CurrentHealth);
        }

        [Test]
        public void Spend_NothingToFortifyAndWealthy_DoesNotRecruitBeyondTheTarget()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            _test.RivalWallet.Deposit(1000);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(0, _spawner.Spawned);
            Assert.AreEqual(1000, _test.RivalWallet.Balance);
        }

        [Test]
        public void Spend_WealthyWithEveryHouseFortified_RepairsEvenLightDamage()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            ClaimedHouse home = _test.ClaimRivalHouse();
            _test.RivalWallet.Deposit(100000);
            for (int call = 0; call < home.Slots.Count; call++)
            {
                _quartermaster.Spend(_test.World);
            }

            home.TakeDamage(home.MaxHealth * 0.1f);
            Assume.That(home.Maintenance, Is.GreaterThan(_test.Settings.Economy.RepairBelowMaintenance));
            _quartermaster.Spend(_test.World);

            Assert.AreEqual(home.MaxHealth, home.CurrentHealth);
            Assert.AreEqual(0, _spawner.Spawned);
        }

        [Test]
        public void Spend_LightDamageBelowComfort_IsNotRepaired()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            ClaimedHouse home = _test.ClaimRivalHouse();
            home.TakeDamage(home.MaxHealth * 0.1f);
            int money = _test.Settings.Economy.ComfortMoney - 1;
            _test.RivalWallet.Deposit(money);

            _quartermaster.Spend(_test.World);

            Assert.Less(home.CurrentHealth, home.MaxHealth);
        }

        [Test]
        public void Spend_NothingToFortifyBelowComfort_KeepsTheMoney()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            int money = _test.Settings.Economy.ComfortMoney - 1;
            _test.RivalWallet.Deposit(money);

            _quartermaster.Spend(_test.World);

            Assert.AreEqual(0, _spawner.Spawned);
            Assert.AreEqual(money, _test.RivalWallet.Balance);
        }

        [Test]
        public void Spend_WealthyWithAFullBase_KeepsBuyingUntilEverySlotIsFilled()
        {
            _spawner.LivingUnits = _test.Settings.Economy.TargetSquadSize;
            ClaimedHouse home = _test.ClaimRivalHouse();
            _test.RivalWallet.Deposit(100000);

            for (int call = 0; call < home.Slots.Count; call++)
            {
                _quartermaster.Spend(_test.World);
            }

            Assert.IsTrue(home.Slots.All(slot => slot.IsFilled));
            Assert.AreEqual(0, _spawner.Spawned);
        }
    }
}
