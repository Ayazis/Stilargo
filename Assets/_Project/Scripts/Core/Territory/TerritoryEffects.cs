using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Income;

namespace Stilargo.Core.Territory
{
    /// <summary>
    /// What territory does in play: houses in a fully owned block take less damage and let their garrison see
    /// farther; a house cut off from its base earns less and cannot be fortified.
    /// </summary>
    public sealed class TerritoryEffects : IHouseProtection, IBuildingBonus, IUpgradePermit, IHouseIncomeModifier
    {
        private const float NoHitChanceReduction = 1f;
        private const float FullIncome = 1f;

        private readonly TerritoryMap _map;
        private readonly TerritorySettings _settings;

        public TerritoryEffects(TerritoryMap map, TerritorySettings settings)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public CombatProtection ProtectionFor(ClaimedHouse house)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            return _map.IsInOwnersFullBlock(house.Building)
                ? new CombatProtection(NoHitChanceReduction, _settings.FullBlockDamageMultiplier)
                : CombatProtection.None;
        }

        public PositionBonus BonusFor(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            return _map.IsInOwnersFullBlock(building)
                ? new PositionBonus(0f, _settings.FullBlockSightBonusMetres, CombatProtection.None)
                : PositionBonus.None;
        }

        public bool CanUpgrade(ClaimedHouse house)
        {
            return _map.IsConnected(house);
        }

        public float IncomeMultiplierFor(ClaimedHouse house)
        {
            return _map.IsConnected(house) ? FullIncome : _settings.IsolatedIncomeMultiplier;
        }
    }
}
