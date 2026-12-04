using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Territory;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The building panel's territory lines. Every building shows its block (counted by the player's own houses) and
    /// any landmark perk; free buildings add their corner bonus; the player's own houses add the connection to the base
    /// and their income multiplier.
    /// </summary>
    public sealed class TerritoryReport
    {
        public const string LoneBuilding = "Block: none, it stands alone";
        public const string Connected = "Connected to your base";
        private const string BlockFormat = "Block: you own {0} of {1}";
        private const string FullBlockFormat = "Block: fully yours (damage ×{0}, sight +{1} m, income +{2})";
        private const string CornerFormat = "Corner: income ×{0}";
        private const string IsolatedFormat = "Cut off from your base: income ×{0}, no fortifying";
        private const string IncomeFormat = "Income here: ×{0}";
        private const string LandmarkFormat = "Landmark: {0} (+{1} income on all your houses, {2})";
        private const string ChurchPerkFormat = "garrison sight +{0} m";
        private const string SchoolPerkFormat = "experience ×{0}";
        private const string TavernPerkFormat = "recruits cost ×{0}";
        private const string MultiplierFormat = "0.##";
        private const string PercentFormat = "0%";

        private static readonly IReadOnlyDictionary<PlotUse, Func<LandmarkSettings, (float IncomeBonus, string Perk)>> LandmarkPerks =
            new Dictionary<PlotUse, Func<LandmarkSettings, (float, string)>>
            {
                { PlotUse.Church, landmarks => (landmarks.ChurchIncomeBonusFraction, Format(ChurchPerkFormat, landmarks.ChurchSightBonusMetres)) },
                { PlotUse.School, landmarks => (landmarks.SchoolIncomeBonusFraction, Format(SchoolPerkFormat, landmarks.SchoolExperienceMultiplier)) },
                { PlotUse.Tavern, landmarks => (landmarks.TavernIncomeBonusFraction, Format(TavernPerkFormat, landmarks.TavernRecruitCostMultiplier)) },
            };

        private readonly TerritoryMap _map;
        private readonly TerritoryEffects _effects;
        private readonly TerritorySettings _settings;

        public TerritoryReport(TerritoryMap map, TerritoryEffects effects, TerritorySettings settings)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _effects = effects ?? throw new ArgumentNullException(nameof(effects));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>A building the player's team owns: block, corner, connection, income and landmark.</summary>
        public IReadOnlyList<string> OwnHouseLines(ClaimedHouse house, Team team)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            var lines = new List<string> { BlockLine(house.Building, team) };
            AddCornerLine(lines, house.Building);
            lines.Add(_map.IsConnected(house) ? Connected : Format(IsolatedFormat, _settings.IsolatedIncomeMultiplier));
            lines.Add(Format(IncomeFormat, _effects.IncomeMultiplierFor(house)));
            AddLandmarkLine(lines, house.Building);
            return lines;
        }

        /// <summary>A building known to be free: block, corner and landmark.</summary>
        public IReadOnlyList<string> FreeBuildingLines(GarrisonBuilding building, Team team)
        {
            var lines = new List<string> { BlockLine(building, team) };
            AddCornerLine(lines, building);
            AddLandmarkLine(lines, building);
            return lines;
        }

        /// <summary>A rival or unknown building: only its block and landmark, which the player can see from outside.</summary>
        public IReadOnlyList<string> OtherBuildingLines(GarrisonBuilding building, Team team)
        {
            var lines = new List<string> { BlockLine(building, team) };
            AddLandmarkLine(lines, building);
            return lines;
        }

        private string BlockLine(GarrisonBuilding building, Team team)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            int block = _map.Blocks.BlockOf(building);
            if (!_map.Blocks.IsTownBlock(block))
            {
                return LoneBuilding;
            }

            IReadOnlyList<GarrisonBuilding> members = _map.Blocks.BuildingsIn(block);
            int owned = members.Count(member => _map.OwnerOf(member) == team);
            if (owned < members.Count)
            {
                return string.Format(CultureInfo.InvariantCulture, BlockFormat, owned, members.Count);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                FullBlockFormat,
                Multiplier(_settings.FullBlockDamageMultiplier),
                Multiplier(_settings.FullBlockSightBonusMetres),
                Percent(_settings.FullBlockIncomeBonusFraction));
        }

        private void AddCornerLine(List<string> lines, GarrisonBuilding building)
        {
            if (_map.Blocks.IsOnCorner(building))
            {
                lines.Add(Format(CornerFormat, _settings.CornerIncomeMultiplier));
            }
        }

        private void AddLandmarkLine(List<string> lines, GarrisonBuilding building)
        {
            PlotUse use = building.Plot.Use;
            if (!LandmarkPerks.TryGetValue(use, out Func<LandmarkSettings, (float IncomeBonus, string Perk)> perkOf))
            {
                return;
            }

            (float incomeBonus, string perk) = perkOf(_settings.Landmarks);
            lines.Add(string.Format(CultureInfo.InvariantCulture, LandmarkFormat, use, Percent(incomeBonus), perk));
        }

        private static string Format(string format, float value)
        {
            return string.Format(CultureInfo.InvariantCulture, format, Multiplier(value));
        }

        private static string Multiplier(float value)
        {
            return value.ToString(MultiplierFormat, CultureInfo.InvariantCulture);
        }

        private static string Percent(float fraction)
        {
            return fraction.ToString(PercentFormat, CultureInfo.InvariantCulture);
        }
    }
}
