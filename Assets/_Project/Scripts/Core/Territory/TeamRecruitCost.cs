using System;
using Stilargo.Core.Fortification;
using Stilargo.Core.Recruitment;

namespace Stilargo.Core.Territory
{
    /// <summary>One team's recruit price modifier, from the landmarks it holds.</summary>
    public sealed class TeamRecruitCost : IRecruitCostModifier
    {
        private readonly LandmarkPerks _perks;
        private readonly Team _team;

        public TeamRecruitCost(LandmarkPerks perks, Team team)
        {
            _perks = perks ?? throw new ArgumentNullException(nameof(perks));
            _team = team;
        }

        public float CostMultiplier => _perks.RecruitCostMultiplierFor(_team);
    }
}
