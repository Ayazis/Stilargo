using System;
using Stilargo.Core.City;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Territory
{
    /// <summary>
    /// Turns held landmarks into bonuses for their team: more income for every house per landmark, and once a team
    /// holds one, the church's sight, the school's experience and the tavern's cheaper recruits.
    /// </summary>
    public sealed class LandmarkPerks : IExperienceModifier
    {
        private const float NoChange = 1f;

        private readonly LandmarkHoldings _holdings;
        private readonly LandmarkSettings _settings;

        public LandmarkPerks(LandmarkHoldings holdings, LandmarkSettings settings)
        {
            _holdings = holdings ?? throw new ArgumentNullException(nameof(holdings));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float IncomeMultiplierFor(Team team)
        {
            return NoChange
                + (_holdings.Count(team, PlotUse.Church) * _settings.ChurchIncomeBonusFraction)
                + (_holdings.Count(team, PlotUse.School) * _settings.SchoolIncomeBonusFraction)
                + (_holdings.Count(team, PlotUse.Tavern) * _settings.TavernIncomeBonusFraction);
        }

        public float SightBonusMetresFor(Team team)
        {
            return _holdings.Holds(team, PlotUse.Church) ? _settings.ChurchSightBonusMetres : 0f;
        }

        public float ExperienceMultiplierFor(Team team)
        {
            return _holdings.Holds(team, PlotUse.School) ? _settings.SchoolExperienceMultiplier : NoChange;
        }

        public float RecruitCostMultiplierFor(Team team)
        {
            return _holdings.Holds(team, PlotUse.Tavern) ? _settings.TavernRecruitCostMultiplier : NoChange;
        }
    }
}
