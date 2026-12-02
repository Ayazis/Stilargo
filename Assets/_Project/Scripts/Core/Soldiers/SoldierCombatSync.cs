using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Soldiers
{
    /// <summary>
    /// Keeps each soldier's unit fighting with its current skills: the bonus is set when the soldier is tracked and
    /// again whenever one of its skills levels up.
    /// </summary>
    public sealed class SoldierCombatSync
    {
        private readonly SoldierCombatModifiers _modifiers;
        private readonly Dictionary<Soldier, UnitCombat> _combatBySoldier = new Dictionary<Soldier, UnitCombat>();
        private readonly Dictionary<Soldier, float> _baseHitChanceBySoldier = new Dictionary<Soldier, float>();

        public SoldierCombatSync(SoldierCombatModifiers modifiers, SkillProgression progression)
        {
            _modifiers = modifiers ?? throw new ArgumentNullException(nameof(modifiers));
            if (progression == null)
            {
                throw new ArgumentNullException(nameof(progression));
            }

            progression.LeveledUp += (soldier, skill, level) => Refresh(soldier);
        }

        /// <param name="baseHitChance">The unit's weapon hit chance before skills.</param>
        public void Track(Soldier soldier, UnitCombat combat, float baseHitChance)
        {
            if (soldier == null)
            {
                throw new ArgumentNullException(nameof(soldier));
            }

            _combatBySoldier.Add(soldier, combat ?? throw new ArgumentNullException(nameof(combat)));
            _baseHitChanceBySoldier.Add(soldier, baseHitChance);
            Refresh(soldier);
        }

        public void Untrack(Soldier soldier)
        {
            _combatBySoldier.Remove(soldier);
            _baseHitChanceBySoldier.Remove(soldier);
        }

        private void Refresh(Soldier soldier)
        {
            if (!_combatBySoldier.TryGetValue(soldier, out UnitCombat combat))
            {
                return;
            }

            combat.SetSkillBonus(_modifiers.BonusFor(_baseHitChanceBySoldier[soldier], soldier));
        }
    }
}
