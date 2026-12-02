using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Soldiers
{
    /// <summary>
    /// Turns a soldier's skills into a combat bonus: Marksmanship raises hit chance, Recon raises sight.
    /// Other skills don't change combat yet.
    /// </summary>
    public sealed class SoldierCombatModifiers
    {
        private readonly SoldierSettings _settings;

        public SoldierCombatModifiers(SoldierSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <param name="baseHitChance">The weapon's hit chance before skills.</param>
        public SkillCombatBonus BonusFor(float baseHitChance, Soldier soldier)
        {
            if (soldier == null)
            {
                throw new ArgumentNullException(nameof(soldier));
            }

            float sight = soldier.Skills.LevelOf(Skill.Recon) * _settings.SightMetresPerReconLevel;
            return new SkillCombatBonus(HitChance(baseHitChance, soldier) - baseHitChance, sight);
        }

        private float HitChance(float baseHitChance, Soldier soldier)
        {
            float boosted = baseHitChance + (soldier.Skills.LevelOf(Skill.Marksmanship) * _settings.HitChancePerMarksmanshipLevel);
            return Math.Max(baseHitChance, Math.Min(_settings.MaxHitChance, boosted));
        }
    }
}
