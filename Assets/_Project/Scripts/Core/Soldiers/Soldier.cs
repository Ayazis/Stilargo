using System;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Soldiers
{
    /// <summary>One individual soldier: a name, a team and skills.</summary>
    public sealed class Soldier
    {
        public Soldier(string name, Team team, SkillSet skills)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A soldier needs a name.", nameof(name));
            }

            Name = name;
            Team = team;
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
        }

        public string Name { get; }

        public Team Team { get; }

        public SkillSet Skills { get; }
    }
}
