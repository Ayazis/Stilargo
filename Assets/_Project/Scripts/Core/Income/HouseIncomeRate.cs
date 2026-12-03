using System;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Income
{
    /// <summary>
    /// What one claimed house earns per second. Size sets the base rate; barricading, occupation and maintenance
    /// each add a bonus on top, so a well-kept, manned fortress earns the most. A destroyed house earns nothing.
    /// </summary>
    public sealed class HouseIncomeRate
    {
        private readonly HouseIncomeSettings _settings;
        private IHouseIncomeModifier _modifier;

        public HouseIncomeRate(HouseIncomeSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Scales every house's earnings by the modifier, e.g. less for houses cut off from the base.</summary>
        public HouseIncomeRate WithModifier(IHouseIncomeModifier modifier)
        {
            _modifier = modifier ?? throw new ArgumentNullException(nameof(modifier));
            return this;
        }

        public float MoneyPerSecond(ClaimedHouse house)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            if (!house.IsAlive)
            {
                return 0f;
            }

            // Landmarks earn more than houses of the same size: a tavern serves the whole quarter.
            return SizeRate(house) * (1f + Bonus(house)) * house.Building.Plot.IncomeMultiplier * ModifierFor(house);
        }

        private float ModifierFor(ClaimedHouse house)
        {
            return _modifier == null ? 1f : _modifier.IncomeMultiplierFor(house);
        }

        private float SizeRate(ClaimedHouse house)
        {
            return _settings.BaseMoneyPerSecondPerHouse + (_settings.MoneyPerSecondPerFloorCell * house.FloorCells);
        }

        private float Bonus(ClaimedHouse house)
        {
            return (_settings.FortifiedBonusFraction * house.FortifiedFraction)
                + (_settings.OccupiedBonusFraction * house.OccupiedFraction)
                + (_settings.MaintenanceBonusFraction * house.Maintenance);
        }
    }
}
