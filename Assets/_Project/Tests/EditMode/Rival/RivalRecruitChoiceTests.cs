using NUnit.Framework;
using Stilargo.Core.Economy;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Rival;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Recruitment;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalRecruitChoiceTests
    {
        private Wallet _wallet;
        private FakeRecruitSpawner _spawner;
        private RivalRecruitChoice _choice;

        [SetUp]
        public void SetUp()
        {
            _wallet = new Wallet();
            _spawner = new FakeRecruitSpawner();
            _choice = new RivalRecruitChoice(TestBarracks.Create(_wallet, new RecruitSettings().WithCooldown(0f), _spawner));
        }

        [Test]
        public void TryRecruit_Rich_BuysSpecialistsInRotation()
        {
            _wallet.Deposit(1000);

            _choice.TryRecruit();
            Assert.AreEqual(6, _spawner.LastSoldier.Skills.LevelOf(Skill.Marksmanship));
            _choice.TryRecruit();
            Assert.AreEqual(6, _spawner.LastSoldier.Skills.LevelOf(Skill.Medical));
            _choice.TryRecruit();
            Assert.AreEqual(6, _spawner.LastSoldier.Skills.LevelOf(Skill.Assault));
            _choice.TryRecruit();
            Assert.AreEqual(6, _spawner.LastSoldier.Skills.LevelOf(Skill.Marksmanship));
            Assert.AreEqual(1000 - (4 * 120), _wallet.Balance);
        }

        [Test]
        public void TryRecruit_CannotAffordSpecialist_BuysTrained()
        {
            _wallet.Deposit(100);

            Assert.AreEqual(RecruitResult.Recruited, _choice.TryRecruit());
            Assert.AreEqual(40, _wallet.Balance);
        }

        [Test]
        public void TryRecruit_Poor_BuysRaw()
        {
            _wallet.Deposit(50);

            Assert.AreEqual(RecruitResult.Recruited, _choice.TryRecruit());
            Assert.AreEqual(15, _wallet.Balance);
        }

        [Test]
        public void TryRecruit_Broke_RecruitsNothing()
        {
            _wallet.Deposit(10);

            Assert.AreEqual(RecruitResult.CannotAfford, _choice.TryRecruit());
            Assert.AreEqual(0, _spawner.Spawned);
        }
    }
}
