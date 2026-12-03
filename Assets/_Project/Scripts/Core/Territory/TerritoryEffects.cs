using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Income;

namespace Stilargo.Core.Territory
{
    /// <summary>
    /// What territory does in play. Houses in a fully owned block take less damage, earn more and let their garrison
    /// see farther; corner buildings earn more; held landmarks raise all the team's income and its garrisons' sight
    /// (church). A house cut off from its base earns less and cannot be fortified.
    /// </summary>
    public sealed class TerritoryEffects : IHouseProtection, IBuildingBonus, IUpgradePermit, IHouseIncomeModifier
    {
        private const float NoChange = 1f;

        private readonly TerritoryMap _map;
        private readonly TerritorySettings _settings;
        private readonly LandmarkPerks _perks;

        public TerritoryEffects(TerritoryMap map, TerritorySettings settings, LandmarkPerks perks)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _perks = perks ?? throw new ArgumentNullException(nameof(perks));
        }

        public CombatProtection ProtectionFor(ClaimedHouse house)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            return _map.IsInOwnersFullBlock(house.Building)
                ? new CombatProtection(NoChange, _settings.FullBlockDamageMultiplier)
                : CombatProtection.None;
        }

        public PositionBonus BonusFor(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            Team? owner = _map.OwnerOf(building);
            if (owner == null)
            {
                return PositionBonus.None;
            }

            float blockSight = _map.IsInOwnersFullBlock(building) ? _settings.FullBlockSightBonusMetres : 0f;
            return new PositionBonus(0f, blockSight + _perks.SightBonusMetresFor(owner.Value), CombatProtection.None);
        }

        public bool CanUpgrade(ClaimedHouse house)
        {
            return _map.IsConnected(house);
        }

        public float IncomeMultiplierFor(ClaimedHouse house)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            if (house.Owner == null)
            {
                return NoChange;
            }

            return ConnectionMultiplier(house) * LocationMultiplier(house.Building) * _perks.IncomeMultiplierFor(house.Owner.Value);
        }

        private float ConnectionMultiplier(ClaimedHouse house)
        {
            return _map.IsConnected(house) ? NoChange : _settings.IsolatedIncomeMultiplier;
        }

        private float LocationMultiplier(GarrisonBuilding building)
        {
            float block = _map.IsInOwnersFullBlock(building) ? NoChange + _settings.FullBlockIncomeBonusFraction : NoChange;
            float corner = _map.Blocks.IsOnCorner(building) ? _settings.CornerIncomeMultiplier : NoChange;
            return block * corner;
        }
    }
}
