using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Soldiers
{
    /// <summary>
    /// Turns a soldier's skills into their side's combat numbers: Marksmanship raises hit chance, Recon raises sight.
    /// Other skills don't change combat yet.
    /// </summary>
    public sealed class SoldierCombatModifiers
    {
        private readonly SoldierSettings _settings;

        public SoldierCombatModifiers(SoldierSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public UnitSideSettings Apply(UnitSideSettings side, Soldier soldier)
        {
            if (side == null)
            {
                throw new ArgumentNullException(nameof(side));
            }

            if (soldier == null)
            {
                throw new ArgumentNullException(nameof(soldier));
            }

            WeaponSettings weapon = side.Weapon.WithHitChance(HitChance(side.Weapon.HitChance, soldier));
            float sight = side.SightRangeMetres + (soldier.Skills.LevelOf(Skill.Recon) * _settings.SightMetresPerReconLevel);
            return new UnitSideSettings(side.MaxHealth, weapon, sight);
        }

        private float HitChance(float baseHitChance, Soldier soldier)
        {
            float boosted = baseHitChance + (soldier.Skills.LevelOf(Skill.Marksmanship) * _settings.HitChancePerMarksmanshipLevel);
            return Math.Max(baseHitChance, Math.Min(_settings.MaxHitChance, boosted));
        }
    }
}
