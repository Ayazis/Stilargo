using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Soldiers
{
    /// <summary>Creates new soldiers with a name from the pool and random starting skill levels.</summary>
    public sealed class SoldierFactory
    {
        private readonly SoldierSettings _settings;
        private readonly IRandomSource _random;

        public SoldierFactory(SoldierSettings settings, IRandomSource random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public Soldier Create(Team team)
        {
            string name = _settings.NamePool[PickIndex(_settings.NamePool.Count)];
            var skills = new SkillSet(_settings.MaxLevel);
            int levelChoices = _settings.StartingLevelMax - _settings.StartingLevelMin + 1;
            foreach (Skill skill in SkillSet.All)
            {
                skills.SetLevel(skill, _settings.StartingLevelMin + PickIndex(levelChoices));
            }

            return new Soldier(name, team, skills);
        }

        // NextFloat is in [0, 1), so the index stays below count; Math.Min guards against float rounding.
        private int PickIndex(int count)
        {
            return Math.Min(count - 1, (int)(_random.NextFloat() * count));
        }
    }
}
