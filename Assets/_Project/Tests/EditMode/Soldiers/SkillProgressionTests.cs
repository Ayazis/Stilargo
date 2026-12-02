using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class SkillProgressionTests
    {
        private const int MaxLevel = 3;

        private readonly List<string> _levelUps = new List<string>();
        private SkillProgression _progression;
        private Soldier _abel;

        [SetUp]
        public void SetUp()
        {
            var settings = new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 20, 50, 100 });
            _progression = new SkillProgression(settings, MaxLevel);
            _progression.LeveledUp += (soldier, skill, level) => _levelUps.Add($"{soldier.Name} {skill} {level}");
            _abel = new Soldier("Abel", Team.Blue, new SkillSet(MaxLevel));
            _levelUps.Clear();
        }

        [Test]
        public void Award_BelowThreshold_KeepsLevelAndStoresExperience()
        {
            _progression.Award(_abel, Skill.Recon, 19);

            Assert.AreEqual(0, _abel.Skills.LevelOf(Skill.Recon));
            Assert.AreEqual(19, _abel.Skills.ExperienceOf(Skill.Recon));
            Assert.IsEmpty(_levelUps);
        }

        [Test]
        public void Award_ReachingThreshold_LevelsUpAndRaisesEvent()
        {
            _progression.Award(_abel, Skill.Recon, 20);

            Assert.AreEqual(1, _abel.Skills.LevelOf(Skill.Recon));
            Assert.AreEqual(0, _abel.Skills.ExperienceOf(Skill.Recon));
            CollectionAssert.AreEqual(new[] { "Abel Recon 1" }, _levelUps);
        }

        [Test]
        public void Award_Thresholds_AreTotalsSoEachLevelCostsTheGap()
        {
            _progression.Award(_abel, Skill.Recon, 20);
            _progression.Award(_abel, Skill.Recon, 29);
            Assert.AreEqual(1, _abel.Skills.LevelOf(Skill.Recon));

            _progression.Award(_abel, Skill.Recon, 1);
            Assert.AreEqual(2, _abel.Skills.LevelOf(Skill.Recon));
        }

        [Test]
        public void Award_LargeAmount_GainsSeveralLevelsAndCarriesTheRest()
        {
            _progression.Award(_abel, Skill.Assault, 55);

            Assert.AreEqual(2, _abel.Skills.LevelOf(Skill.Assault));
            Assert.AreEqual(5, _abel.Skills.ExperienceOf(Skill.Assault));
            CollectionAssert.AreEqual(new[] { "Abel Assault 1", "Abel Assault 2" }, _levelUps);
        }

        [Test]
        public void Award_StartingLevel_CountsFromThatLevel()
        {
            _abel.Skills.SetLevel(Skill.Marksmanship, 2);

            _progression.Award(_abel, Skill.Marksmanship, 50);

            Assert.AreEqual(3, _abel.Skills.LevelOf(Skill.Marksmanship));
        }

        [Test]
        public void Award_CapsAtMaxLevel()
        {
            _progression.Award(_abel, Skill.Medical, 1000);

            Assert.AreEqual(MaxLevel, _abel.Skills.LevelOf(Skill.Medical));
            Assert.AreEqual(MaxLevel, _levelUps.Count);
        }

        [Test]
        public void Award_AtMaxLevel_IsIgnored()
        {
            _abel.Skills.SetLevel(Skill.Medical, MaxLevel);

            _progression.Award(_abel, Skill.Medical, 500);

            Assert.AreEqual(0, _abel.Skills.ExperienceOf(Skill.Medical));
            Assert.IsEmpty(_levelUps);
        }

        [Test]
        public void Award_OnlyChangesTheAwardedSkill()
        {
            _progression.Award(_abel, Skill.Engineering, 60);

            Assert.AreEqual(0, _abel.Skills.LevelOf(Skill.Recon));
        }

        [Test]
        public void Constructor_FewerThresholdsThanMaxLevel_Throws()
        {
            var settings = new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 20, 50 });

            Assert.Throws<ArgumentException>(() => new SkillProgression(settings, MaxLevel));
        }
    }
}
