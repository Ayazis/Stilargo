using System;
using NUnit.Framework;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class SkillSetTests
    {
        private const int MaxLevel = 5;

        [Test]
        public void New_EverySkillStartsAtZero()
        {
            var skills = new SkillSet(MaxLevel);

            foreach (Skill skill in SkillSet.All)
            {
                Assert.AreEqual(0, skills.LevelOf(skill));
                Assert.AreEqual(0, skills.ExperienceOf(skill));
            }
        }

        [Test]
        public void All_HoldsTheFivePhaseTwoSkills()
        {
            Assert.AreEqual(5, SkillSet.All.Count);
        }

        [Test]
        public void SetLevel_ChangesOnlyThatSkill()
        {
            var skills = new SkillSet(MaxLevel);

            skills.SetLevel(Skill.Recon, 3);

            Assert.AreEqual(3, skills.LevelOf(Skill.Recon));
            Assert.AreEqual(0, skills.LevelOf(Skill.Marksmanship));
        }

        [TestCase(-1)]
        [TestCase(MaxLevel + 1)]
        public void SetLevel_OutsideRange_Throws(int level)
        {
            var skills = new SkillSet(MaxLevel);

            Assert.Throws<ArgumentOutOfRangeException>(() => skills.SetLevel(Skill.Assault, level));
        }

        [Test]
        public void AddExperience_Accumulates()
        {
            var skills = new SkillSet(MaxLevel);

            skills.AddExperience(Skill.Medical, 4);
            skills.AddExperience(Skill.Medical, 6);

            Assert.AreEqual(10, skills.ExperienceOf(Skill.Medical));
            Assert.AreEqual(0, skills.LevelOf(Skill.Medical));
        }

        [Test]
        public void AddExperience_Negative_Throws()
        {
            var skills = new SkillSet(MaxLevel);

            Assert.Throws<ArgumentOutOfRangeException>(() => skills.AddExperience(Skill.Medical, -1));
        }

        [Test]
        public void SpendExperience_TakesPointsAway()
        {
            var skills = new SkillSet(MaxLevel);
            skills.AddExperience(Skill.Recon, 10);

            skills.SpendExperience(Skill.Recon, 4);

            Assert.AreEqual(6, skills.ExperienceOf(Skill.Recon));
        }

        [Test]
        public void SpendExperience_MoreThanStored_Throws()
        {
            var skills = new SkillSet(MaxLevel);
            skills.AddExperience(Skill.Recon, 3);

            Assert.Throws<ArgumentOutOfRangeException>(() => skills.SpendExperience(Skill.Recon, 4));
        }

        [Test]
        public void SetLevel_RaisesLevelRevision()
        {
            var skills = new SkillSet(MaxLevel);
            int before = skills.LevelRevision;

            skills.SetLevel(Skill.Assault, 1);

            Assert.AreEqual(before + 1, skills.LevelRevision);
        }

        [Test]
        public void New_MaxLevelBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SkillSet(0));
        }
    }
}
