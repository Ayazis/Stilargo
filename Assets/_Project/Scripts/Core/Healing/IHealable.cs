using Stilargo.Core.Fortification;

namespace Stilargo.Core.Healing
{
    /// <summary>Something that can regain health, e.g. a soldier resting in a garrison slot.</summary>
    public interface IHealable
    {
        /// <summary>True when it fights for <paramref name="team"/>, so it may rest in that team's houses.</summary>
        bool IsOnTeam(Team team);

        /// <summary>Restores this share of its maximum health, capped at the maximum.</summary>
        void HealFraction(float fractionOfMax);
    }
}
