using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Combat;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Each frame, the nearest standing teammate next to a downed unit gives first aid, which slows the bleeding.
    /// A medic earns Medical experience once for each downed teammate they tend.
    /// </summary>
    internal sealed class FieldMedicine
    {
        private readonly FirstAidRule _rule;
        private readonly SoldierExperienceFeed _experience;
        private readonly Dictionary<CombatUnit, HashSet<CombatUnit>> _medicsByPatient = new Dictionary<CombatUnit, HashSet<CombatUnit>>();

        public FieldMedicine(FirstAidRule rule, SoldierExperienceFeed experience)
        {
            _rule = rule ?? throw new ArgumentNullException(nameof(rule));
            _experience = experience ?? throw new ArgumentNullException(nameof(experience));
        }

        /// <param name="standing">The team's units that can still act.</param>
        /// <param name="downed">The team's downed units.</param>
        public void Tick(IReadOnlyList<ICombatTarget> standing, IReadOnlyList<CombatUnit> downed)
        {
            foreach (CombatUnit patient in downed)
            {
                Treat(patient, NearestMedic(patient, standing));
            }
        }

        /// <summary>Call when a patient is rescued or dies, so a later downing pays the medics again.</summary>
        public void Forget(CombatUnit patient)
        {
            _medicsByPatient.Remove(patient);
        }

        private void Treat(CombatUnit patient, CombatUnit medic)
        {
            if (medic == null)
            {
                patient.SetBleedMultiplier(FirstAidRule.Unaided);
                return;
            }

            Soldier soldier = _experience.SoldierOf(medic);
            patient.SetBleedMultiplier(_rule.BleedMultiplierFor(soldier.Skills.LevelOf(Skill.Medical)));
            if (!_medicsByPatient.TryGetValue(patient, out HashSet<CombatUnit> medics))
            {
                medics = new HashSet<CombatUnit>();
                _medicsByPatient.Add(patient, medics);
            }

            if (medics.Add(medic))
            {
                _experience.Awards.Heal(soldier);
            }
        }

        private CombatUnit NearestMedic(CombatUnit patient, IReadOnlyList<ICombatTarget> standing)
        {
            CombatUnit nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (ICombatTarget target in standing)
            {
                if (!(target is CombatUnit medic) || !_rule.IsInReach(medic.Position, patient.Position))
                {
                    continue;
                }

                float distance = GroundDistance.Between(medic.Position, patient.Position);
                if (distance < nearestDistance)
                {
                    nearest = medic;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }
    }
}
