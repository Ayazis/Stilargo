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
        private const float BaseSight = 20f;

        private SoldierCombatModifiers _modifiers;
        private UnitSideSettings _side;

        [SetUp]
        public void SetUp()
        {
            var settings = new SoldierSettings().WithMarksmanship(0.02f, 0.95f).WithSightPerReconLevel(0.5f);
            _modifiers = new SoldierCombatModifiers(settings);
            var weapon = new WeaponSettings(10f, 14f, 1f).WithHitChance(BaseHitChance);
            _side = new UnitSideSettings(250f, weapon, BaseSight);
        }

        [Test]
        public void Apply_LevelZero_KeepsBaseNumbers()
        {
            UnitSideSettings result = _modifiers.Apply(_side, SoldierWith(0, 0));

            Assert.AreEqual(BaseHitChance, result.Weapon.HitChance, Tolerance);
            Assert.AreEqual(BaseSight, result.SightRangeMetres, Tolerance);
        }

        [Test]
        public void Apply_Marksmanship_RaisesHitChancePerLevel()
        {
            UnitSideSettings result = _modifiers.Apply(_side, SoldierWith(5, 0));

            Assert.AreEqual(0.7f, result.Weapon.HitChance, Tolerance);
        }

        [Test]
        public void Apply_Marksmanship_CapsAtMaxHitChance()
        {
            var settings = new SoldierSettings().WithMarksmanship(0.1f, 0.95f);

            UnitSideSettings result = new SoldierCombatModifiers(settings).Apply(_side, SoldierWith(10, 0));

            Assert.AreEqual(0.95f, result.Weapon.HitChance, Tolerance);
        }

        [Test]
        public void Apply_BaseAboveCap_KeepsBase()
        {
            var settings = new SoldierSettings().WithMarksmanship(0.02f, 0.5f);

            UnitSideSettings result = new SoldierCombatModifiers(settings).Apply(_side, SoldierWith(3, 0));

            Assert.AreEqual(BaseHitChance, result.Weapon.HitChance, Tolerance);
        }

        [Test]
        public void Apply_Recon_AddsSightPerLevel()
        {
            UnitSideSettings result = _modifiers.Apply(_side, SoldierWith(0, 4));

            Assert.AreEqual(BaseSight + 2f, result.SightRangeMetres, Tolerance);
        }

        [Test]
        public void Apply_OtherSkills_ChangeNothing()
        {
            Soldier soldier = SoldierWith(0, 0);
            soldier.Skills.SetLevel(Skill.Assault, 10);
            soldier.Skills.SetLevel(Skill.Medical, 10);
            soldier.Skills.SetLevel(Skill.Engineering, 10);

            UnitSideSettings result = _modifiers.Apply(_side, soldier);

            Assert.AreEqual(BaseHitChance, result.Weapon.HitChance, Tolerance);
            Assert.AreEqual(BaseSight, result.SightRangeMetres, Tolerance);
            Assert.AreEqual(_side.Weapon.Damage, result.Weapon.Damage, Tolerance);
            Assert.AreEqual(_side.MaxHealth, result.MaxHealth, Tolerance);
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
