using Stilargo.Core.Fortification;

namespace Stilargo.Core.Soldiers
{
    /// <summary>Scales the experience a team's soldiers earn, e.g. more while the team holds a school.</summary>
    public interface IExperienceModifier
    {
        /// <summary>1 leaves the experience as it is.</summary>
        float ExperienceMultiplierFor(Team team);
    }
}
