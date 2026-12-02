using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class SoldierCombatSyncTests
    {
        private const float Tolerance = 0.0001f;
        private const float BaseHitChance = 0.5f;
        private const float BaseSight = 20f;

        private SkillProgression _progression;
        private SoldierCombatSync _sync;
        private Weapon _weapon;
        private CombatAwareness _awareness;
        private UnitCombat _combat;
        private Soldier _abel;

        [SetUp]
        public void SetUp()
        {
            var soldiers = new SoldierSettings().WithMarksmanship(0.1f, 0.95f).WithSightPerReconLevel(1f);
            var experience = new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 });
            _progression = new SkillProgression(experience, soldiers.MaxLevel);
            _sync = new SoldierCombatSync(new SoldierCombatModifiers(soldiers), _progression);
            _weapon = new Weapon(new WeaponSettings(10f, 14f, 1f).WithHitChance(BaseHitChance));
            _awareness = new CombatAwareness(BaseSight);
            _combat = new UnitCombat(_weapon, new NearestTargetPriority(), _awareness);
            _abel = new Soldier("Abel", Team.Blue, new SkillSet(soldiers.MaxLevel));
        }

        [Test]
        public void Track_AppliesCurrentLevels()
        {
            _abel.Skills.SetLevel(Skill.Marksmanship, 2);
            _abel.Skills.SetLevel(Skill.Recon, 3);

            _sync.Track(_abel, _combat, BaseHitChance);

            Assert.AreEqual(0.7f, _weapon.EffectiveHitChance, Tolerance);
            Assert.AreEqual(BaseSight + 3f, _awareness.EffectiveSightRange, Tolerance);
        }

        [Test]
        public void MarksmanshipLevelUp_RaisesHitChanceInTheRunningUnit()
        {
            _sync.Track(_abel, _combat, BaseHitChance);

            _progression.Award(_abel, Skill.Marksmanship, 10);

            Assert.AreEqual(0.6f, _weapon.EffectiveHitChance, Tolerance);
        }

        [Test]
        public void ReconLevelUp_RaisesSightInTheRunningUnit()
        {
            _sync.Track(_abel, _combat, BaseHitChance);

            _progression.Award(_abel, Skill.Recon, 20);

            Assert.AreEqual(BaseSight + 2f, _awareness.EffectiveSightRange, Tolerance);
        }

        [Test]
        public void SkillBonus_KeepsThePositionBonus()
        {
            _sync.Track(_abel, _combat, BaseHitChance);
            _combat.SetPositionBonus(new PositionBonus(0f, 5f, CombatProtection.None));

            _progression.Award(_abel, Skill.Recon, 10);

            Assert.AreEqual(BaseSight + 5f + 1f, _awareness.EffectiveSightRange, Tolerance);
        }

        [Test]
        public void Untrack_StopsUpdates()
        {
            _sync.Track(_abel, _combat, BaseHitChance);
            _sync.Untrack(_abel);

            _progression.Award(_abel, Skill.Marksmanship, 10);

            Assert.AreEqual(BaseHitChance, _weapon.EffectiveHitChance, Tolerance);
        }

        [Test]
        public void LevelUpOfAnotherSoldier_LeavesThisUnitAlone()
        {
            _sync.Track(_abel, _combat, BaseHitChance);
            var bruno = new Soldier("Bruno", Team.Blue, new SkillSet(SoldierSettings.DefaultMaxLevel));

            _progression.Award(bruno, Skill.Marksmanship, 10);

            Assert.AreEqual(BaseHitChance, _weapon.EffectiveHitChance, Tolerance);
        }

        [Test]
        public void HigherHitChance_HitsOnARollThatMissedBefore()
        {
            var weapon = new Weapon(new WeaponSettings(10f, 14f, 1f).WithHitChance(BaseHitChance), new FakeRandomSource(0.55f));
            var target = new FakeCombatTarget(new Vector3(1f, 0f, 0f), 100f);

            weapon.SetHitChanceBonus(0.1f);

            Assert.AreEqual(FireOutcome.Hit, weapon.TryFire(Vector3.Zero, target));
        }
    }
}
