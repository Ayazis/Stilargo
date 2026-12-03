using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Recruitment
{
    public sealed class RecruitOutfitterTests
    {
        private const float AlmostOne = 0.999f;

        [Test]
        public void Outfit_Raw_StaysInTheRawRange()
        {
            Soldier soldier = Outfit(RecruitOrder.Raw, AlmostOne);

            foreach (Skill skill in SkillSet.All)
            {
                Assert.AreEqual(1, soldier.Skills.LevelOf(skill));
            }
        }

        [Test]
        public void Outfit_Trained_RollsAcrossTheTrainedRange()
        {
            Assert.AreEqual(2, Outfit(RecruitOrder.Trained, 0f).Skills.LevelOf(Skill.Recon));
            Assert.AreEqual(4, Outfit(RecruitOrder.Trained, AlmostOne).Skills.LevelOf(Skill.Recon));
        }

        [Test]
        public void Outfit_Specialist_OnlyTheChosenSkillIsHigh()
        {
            Soldier soldier = Outfit(RecruitOrder.Specialist(Skill.Engineering), AlmostOne);

            Assert.AreEqual(7, soldier.Skills.LevelOf(Skill.Engineering));
            Assert.AreEqual(3, soldier.Skills.LevelOf(Skill.Assault));
        }

        [Test]
        public void HighestStartingLevel_IsTheSpecialistsTop()
        {
            Assert.AreEqual(7, new RecruitSettings().HighestStartingLevel);
        }

        private static Soldier Outfit(RecruitOrder order, float roll)
        {
            var soldier = new Soldier("Test", Team.Blue, new SkillSet(SoldierSettings.DefaultMaxLevel));
            new RecruitOutfitter(new RecruitSettings(), new FakeRandomSource(roll)).Outfit(soldier, order);
            return soldier;
        }
    }
}
