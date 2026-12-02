using System;
using System.Collections.Generic;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// Short "Abel: Marksmanship 4" lines for one team's level-ups, selected or not. Each line shows for a few
    /// seconds; when too many come at once, the oldest make way.
    /// </summary>
    public sealed class LevelUpNotices
    {
        private readonly List<string> _lines = new List<string>();
        private readonly List<float> _remainingSeconds = new List<float>();
        private readonly ExperienceSettings _settings;
        private readonly Team _team;

        public LevelUpNotices(SkillProgression progression, Team team, ExperienceSettings settings)
        {
            if (progression == null)
            {
                throw new ArgumentNullException(nameof(progression));
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _team = team;
            progression.LeveledUp += Announce;
        }

        /// <summary>The notices to show, oldest first.</summary>
        public IReadOnlyList<string> Lines => _lines;

        /// <summary>Goes up whenever <see cref="Lines"/> changes, so a view only redraws then.</summary>
        public int Revision { get; private set; }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            for (int index = _lines.Count - 1; index >= 0; index--)
            {
                _remainingSeconds[index] -= deltaSeconds;
                if (_remainingSeconds[index] <= 0f)
                {
                    RemoveAt(index);
                }
            }
        }

        private void Announce(Soldier soldier, Skill skill, int level)
        {
            if (soldier.Team != _team)
            {
                return;
            }

            if (_lines.Count == _settings.MaxLevelUpNotices)
            {
                RemoveAt(0);
            }

            _lines.Add(HudText.LevelUp(soldier.Name, skill, level));
            _remainingSeconds.Add(_settings.LevelUpNoticeSeconds);
            Revision++;
        }

        private void RemoveAt(int index)
        {
            _lines.RemoveAt(index);
            _remainingSeconds.RemoveAt(index);
            Revision++;
        }
    }
}
