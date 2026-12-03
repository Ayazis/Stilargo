using NUnit.Framework;
using Stilargo.Core.Economy;
using Stilargo.Core.Hud;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;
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
            var settings = new RecruitSettings().WithCooldown(3f).WithMaxLivingUnits(5);
            _menu = new RecruitMenu(TestBarracks.Create(_wallet, settings, _spawner));
        }

        [Test]
        public void Offers_ShowEachTiersPrice()
        {
            StringAssert.Contains("35", _menu.OfferLabel(RecruitOrder.Raw));
            StringAssert.Contains("60", _menu.OfferLabel(RecruitOrder.Trained));
            StringAssert.Contains("120", _menu.SpecialistHeader);
            Assert.AreEqual(SkillSet.All.Count, _menu.SpecialistOffers.Count);
            Assert.AreEqual("Medical", _menu.OfferLabel(RecruitOrder.Specialist(Skill.Medical)));
            Assert.AreEqual("Soldiers: 4 / 5", _menu.StrengthText);
        }

        [Test]
        public void SomeMoney_EnablesOnlyAffordableTiers()
        {
            _wallet.Deposit(60);

            Assert.IsTrue(_menu.CanRecruit(RecruitOrder.Raw));
            Assert.IsTrue(_menu.CanRecruit(RecruitOrder.Trained));
            Assert.IsFalse(_menu.CanRecruit(RecruitOrder.Specialist(Skill.Recon)));
            Assert.AreEqual("Ready", _menu.StatusText);
        }

        [Test]
        public void AfterRecruiting_ShowsTheCapThenTraining()
        {
            _wallet.Deposit(200);

            _menu.Recruit(RecruitOrder.Specialist(Skill.Recon));

            Assert.AreEqual(1, _spawner.Spawned);
            Assert.AreEqual("Barracks full", _menu.StatusText);
            _spawner.LivingUnits = 1;
            StringAssert.StartsWith("Training", _menu.StatusText);
        }
    }
}
