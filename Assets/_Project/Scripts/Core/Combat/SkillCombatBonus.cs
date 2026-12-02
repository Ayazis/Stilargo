using System;

namespace Stilargo.Core.Combat
{
    /// <summary>What a unit's skills add to its combat numbers: hit chance (0 to 1) and sight in metres.</summary>
    public readonly struct SkillCombatBonus
    {
        public static readonly SkillCombatBonus None = new SkillCombatBonus(0f, 0f);

        public SkillCombatBonus(float hitChance, float sightMetres)
        {
            if (!(hitChance >= 0f && hitChance <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(hitChance), hitChance, "Hit chance bonus must be in [0, 1].");
            }

            HitChance = hitChance;
            SightMetres = BonusMetres.Require(sightMetres, nameof(sightMetres));
        }

        public float HitChance { get; }

        public float SightMetres { get; }
    }
}
