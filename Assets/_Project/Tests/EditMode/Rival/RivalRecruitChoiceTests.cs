using NUnit.Framework;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Rival;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Recruitment;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalRecruitChoiceTests
    {
        private const int SpecialistLevel = 4;

        private RivalTestWorld _test;
        private FakeRecruitSpawner _spawner;
        private RivalRecruitChoice _choice;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _spawner = new FakeRecruitSpawner();
            _choice = new RivalRecruitChoice(TestBarracks.Create(_test.RivalWallet, new RecruitSettings().WithCooldown(0f), _spawner));
            foreach (FakeRivalUnit unit in _test.Units)
            {
                unit.Skills = new SkillSet(SoldierSettings.DefaultMaxLevel);
            }
        }

        [Test]
        public void NeededSkill_NoMedic_IsMedical()
        {
            Assert.AreEqual(Skill.Medical, RivalRecruitChoice.NeededSkill(_test.Units, SpecialistLevel));
        }

        [Test]
        public void NeededSkill_MedicButNoScout_IsRecon()
        {
            _test.Units[0].Skills.SetLevel(Skill.Medical, SpecialistLevel);

            Assert.AreEqual(Skill.Recon, RivalRecruitChoice.NeededSkill(_test.Units, SpecialistLevel));
        }

        [Test]
        public void NeededSkill_MedicAndScout_IsTheWeakerFightingSkill()
        {
            _test.Units[0].Skills.SetLevel(Skill.Medical, SpecialistLevel);
            _test.Units[1].Skills.SetLevel(Skill.Recon, SpecialistLevel);
            _test.Units[1].Skills.SetLevel(Skill.Marksmanship, 5);

            Assert.AreEqual(Skill.Assault, RivalRecruitChoice.NeededSkill(_test.Units, SpecialistLevel));
        }

        [Test]
        public void TryRecruit_Rich_BuysASpecialistInTheNeededSkill()
        {
            _test.RivalWallet.Deposit(1000);

            Assert.AreEqual(RecruitResult.Recruited, _choice.TryRecruit(_test.World));

            Assert.AreEqual(6, _spawner.LastSoldier.Skills.LevelOf(Skill.Medical));
            Assert.AreEqual(1000 - 120, _test.RivalWallet.Balance);
        }

        [Test]
        public void TryRecruit_CannotAffordSpecialist_BuysTrained()
        {
            _test.RivalWallet.Deposit(100);

            Assert.AreEqual(RecruitResult.Recruited, _choice.TryRecruit(_test.World));
            Assert.AreEqual(40, _test.RivalWallet.Balance);
        }

        [Test]
        public void TryRecruit_PoorAndShortOfSoldiers_BuysRaw()
        {
            _test.RivalWallet.Deposit(50);

            Assert.AreEqual(RecruitResult.Recruited, _choice.TryRecruit(_test.World));
            Assert.AreEqual(15, _test.RivalWallet.Balance);
        }

        [Test]
        public void TryRecruit_PoorWithAFullSquad_SavesUp()
        {
            _test.Settings.Economy.WithGrowth(1, 60f);
            _spawner.LivingUnits = 1;
            _test.RivalWallet.Deposit(50);

            Assert.AreEqual(RecruitResult.CannotAfford, _choice.TryRecruit(_test.World));
            Assert.AreEqual(0, _spawner.Spawned);
        }
    }
}
