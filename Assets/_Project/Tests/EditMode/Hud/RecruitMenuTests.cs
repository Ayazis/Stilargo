using NUnit.Framework;
using Stilargo.Core.Economy;
using Stilargo.Core.Hud;
using Stilargo.Core.Recruitment;
using Stilargo.Tests.EditMode.Recruitment;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class RecruitMenuTests
    {
        private Wallet _wallet;
        private FakeRecruitSpawner _spawner;
        private RecruitMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _wallet = new Wallet();
            _spawner = new FakeRecruitSpawner { LivingUnits = 4 };
            var settings = new RecruitSettings().WithCost(60).WithCooldown(3f).WithMaxLivingUnits(5);
            _menu = new RecruitMenu(new Barracks(_wallet, settings, _spawner));
        }

        [Test]
        public void Ready_ShowsThePrice()
        {
            _wallet.Deposit(60);

            Assert.IsTrue(_menu.CanRecruit);
            StringAssert.Contains("60", _menu.ButtonText);
            Assert.AreEqual("Soldiers: 4 / 5", _menu.StrengthText);
        }

        [Test]
        public void TooPoor_IsDisabled()
        {
            Assert.IsFalse(_menu.CanRecruit);
            StringAssert.StartsWith("Need", _menu.ButtonText);
        }

        [Test]
        public void AfterRecruiting_ShowsTheCapThenTraining()
        {
            _wallet.Deposit(120);

            _menu.Recruit();

            Assert.AreEqual(1, _spawner.Spawned);
            Assert.AreEqual("Barracks full", _menu.ButtonText);
            _spawner.LivingUnits = 1;
            StringAssert.StartsWith("Training", _menu.ButtonText);
        }
    }
}
