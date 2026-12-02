using System;
using System.Collections.Generic;

namespace Stilargo.Core.Soldiers
{
    /// <summary>Turns what soldiers do into experience in the matching skill.</summary>
    public sealed class ExperienceAwards
    {
        private readonly ExperienceSettings _settings;
        private readonly SkillProgression _progression;

        public ExperienceAwards(ExperienceSettings settings, SkillProgression progression)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _progression = progression ?? throw new ArgumentNullException(nameof(progression));
        }

        /// <summary>The soldier's shot hit an enemy soldier.</summary>
        public void Hit(Soldier shooter)
        {
            _progression.Award(shooter, Skill.Marksmanship, _settings.ExperiencePerHit);
        }

        /// <summary>The soldier's shot killed an enemy soldier.</summary>
        public void Kill(Soldier shooter)
        {
            _progression.Award(shooter, Skill.Assault, _settings.ExperiencePerKill);
        }

        /// <summary>An enemy came into the soldier's view.</summary>
        public void Sighting(Soldier spotter)
        {
            _progression.Award(spotter, Skill.Recon, _settings.ExperiencePerSighting);
        }

        /// <summary>The soldier healed someone. Nothing heals yet; the injuries step will call this.</summary>
        public void Heal(Soldier medic)
        {
            _progression.Award(medic, Skill.Medical, _settings.ExperiencePerHeal);
        }

        /// <summary>A house was repaired; every soldier in it gets the full award.</summary>
        public void Repair(IEnumerable<Soldier> crew)
        {
            AwardEach(crew, _settings.ExperiencePerRepair);
        }

        /// <summary>A fortification was built; every soldier in the house gets the full award.</summary>
        public void Fortification(IEnumerable<Soldier> crew)
        {
            AwardEach(crew, _settings.ExperiencePerFortification);
        }

        private void AwardEach(IEnumerable<Soldier> crew, int points)
        {
            if (crew == null)
            {
                throw new ArgumentNullException(nameof(crew));
            }

            foreach (Soldier soldier in crew)
            {
                _progression.Award(soldier, Skill.Engineering, points);
            }
        }
    }
}
