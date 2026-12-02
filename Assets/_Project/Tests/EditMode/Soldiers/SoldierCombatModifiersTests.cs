using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class SoldierCombatModifiersTests
    {
        private const float Tolerance = 0.0001f;
        private const float BaseHitChance = 0.6f;

        private SoldierCombatModifiers _modifiers;

        [SetUp]
        public void SetUp()
        {
            var settings = new SoldierSettings().WithMarksmanship(0.02f, 0.95f).WithSightPerReconLevel(0.5f);
            _modifiers = new SoldierCombatModifiers(settings);
        }

        [Test]
        public void BonusFor_LevelZero_IsNone()
        {
            SkillCombatBonus bonus = _modifiers.BonusFor(BaseHitChance, SoldierWith(0, 0));

            Assert.AreEqual(0f, bonus.HitChance, Tolerance);
            Assert.AreEqual(0f, bonus.SightMetres, Tolerance);
        }

        [Test]
        public void BonusFor_Marksmanship_AddsHitChancePerLevel()
        {
            SkillCombatBonus bonus = _modifiers.BonusFor(BaseHitChance, SoldierWith(5, 0));

            Assert.AreEqual(0.1f, bonus.HitChance, Tolerance);
        }

        [Test]
        public void BonusFor_Marksmanship_StopsAtMaxHitChance()
        {
            var settings = new SoldierSettings().WithMarksmanship(0.1f, 0.95f);

            SkillCombatBonus bonus = new SoldierCombatModifiers(settings).BonusFor(BaseHitChance, SoldierWith(10, 0));

            Assert.AreEqual(0.35f, bonus.HitChance, Tolerance);
        }

        [Test]
        public void BonusFor_BaseAboveCap_AddsNothing()
        {
            var settings = new SoldierSettings().WithMarksmanship(0.02f, 0.5f);

            SkillCombatBonus bonus = new SoldierCombatModifiers(settings).BonusFor(BaseHitChance, SoldierWith(3, 0));

            Assert.AreEqual(0f, bonus.HitChance, Tolerance);
        }

        [Test]
        public void BonusFor_Recon_AddsSightPerLevel()
        {
            SkillCombatBonus bonus = _modifiers.BonusFor(BaseHitChance, SoldierWith(0, 4));

            Assert.AreEqual(2f, bonus.SightMetres, Tolerance);
        }

        [Test]
        public void BonusFor_OtherSkills_ChangeNothing()
        {
            Soldier soldier = SoldierWith(0, 0);
            soldier.Skills.SetLevel(Skill.Assault, 10);
            soldier.Skills.SetLevel(Skill.Medical, 10);
            soldier.Skills.SetLevel(Skill.Engineering, 10);

            SkillCombatBonus bonus = _modifiers.BonusFor(BaseHitChance, soldier);

            Assert.AreEqual(0f, bonus.HitChance, Tolerance);
            Assert.AreEqual(0f, bonus.SightMetres, Tolerance);
        }

        private static Soldier SoldierWith(int marksmanship, int recon)
        {
            var skills = new SkillSet(SoldierSettings.DefaultMaxLevel);
            skills.SetLevel(Skill.Marksmanship, marksmanship);
            skills.SetLevel(Skill.Recon, recon);
            return new Soldier("Abel", Team.Blue, skills);
        }
    }
}
