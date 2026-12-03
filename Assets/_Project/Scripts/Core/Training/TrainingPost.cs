using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Training
{
    /// <summary>One house's training: the team that set it up and the skill its soldiers drill.</summary>
    internal readonly struct TrainingPost
    {
        public TrainingPost(Team team, Skill skill)
        {
            Team = team;
            Skill = skill;
        }

        public Team Team { get; }

        public Skill Skill { get; }
    }
}
