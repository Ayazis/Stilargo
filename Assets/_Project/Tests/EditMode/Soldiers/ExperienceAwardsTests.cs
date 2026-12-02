using System;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class ExperienceAwardsTests
    {
        private const int PerHit = 3;
        private const int PerKill = 7;
        private const int PerSighting = 2;
        private const int PerRepair = 4;
        private const int PerFortification = 6;
        private const int PerHeal = 5;

        private ExperienceAwards _awards;
        private Soldier _abel;
        private Soldier _bruno;

        [SetUp]
        public void SetUp()
        {
            ExperienceSettings settings = new ExperienceSettings()
                .WithCombatAwards(PerHit, PerKill, PerSighting)
                .WithSupportAwards(PerRepair, PerFortification, PerHeal)
                .WithTotalExperiencePerLevel(new[] { 1000, 2000, 3000 });
            _awards = new ExperienceAwards(settings, new SkillProgression(settings, 3));
            _abel = NewSoldier("Abel");
            _bruno = NewSoldier("Bruno");
        }

        [Test]
        public void Hit_GivesMarksmanship()
        {
            _awards.Hit(_abel);

            Assert.AreEqual(PerHit, _abel.Skills.ExperienceOf(Skill.Marksmanship));
        }

        [Test]
        public void Kill_GivesAssault()
        {
            _awards.Kill(_abel);

            Assert.AreEqual(PerKill, _abel.Skills.ExperienceOf(Skill.Assault));
        }

        [Test]
        public void Sighting_GivesRecon()
        {
            _awards.Sighting(_abel);

            Assert.AreEqual(PerSighting, _abel.Skills.ExperienceOf(Skill.Recon));
        }

        [Test]
        public void Heal_GivesMedical()
        {
            _awards.Heal(_abel);

            Assert.AreEqual(PerHeal, _abel.Skills.ExperienceOf(Skill.Medical));
        }

        [Test]
        public void Repair_GivesEveryCrewMemberEngineering()
        {
            _awards.Repair(new[] { _abel, _bruno });

            Assert.AreEqual(PerRepair, _abel.Skills.ExperienceOf(Skill.Engineering));
            Assert.AreEqual(PerRepair, _bruno.Skills.ExperienceOf(Skill.Engineering));
        }

        [Test]
        public void Fortification_GivesEveryCrewMemberEngineering()
        {
            _awards.Fortification(new[] { _abel, _bruno });

            Assert.AreEqual(PerFortification, _abel.Skills.ExperienceOf(Skill.Engineering));
            Assert.AreEqual(PerFortification, _bruno.Skills.ExperienceOf(Skill.Engineering));
        }

        [Test]
        public void Fortification_EmptyCrew_GivesNothing()
        {
            Assert.DoesNotThrow(() => _awards.Fortification(Array.Empty<Soldier>()));
        }

        [Test]
        public void Hit_DoesNotTouchOtherSkills()
        {
            _awards.Hit(_abel);

            Assert.AreEqual(0, _abel.Skills.ExperienceOf(Skill.Assault));
            Assert.AreEqual(0, _abel.Skills.ExperienceOf(Skill.Recon));
        }

        private static Soldier NewSoldier(string name)
        {
            return new Soldier(name, Team.Blue, new SkillSet(3));
        }
    }
}
