using System;
using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Recruitment;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Spends the rival's money by the player's prices, one purchase per decision: first it repairs a run-down
    /// house, then it recruits until the squad has its target size, then it fortifies its base, cheapest first,
    /// while keeping a reserve.
    /// </summary>
    public sealed class RivalQuartermaster : IRivalSpender
    {
        private readonly RivalPurse _purse;
        private readonly Barracks _barracks;

        public RivalQuartermaster(RivalPurse purse, Barracks barracks)
        {
            _purse = purse ?? throw new ArgumentNullException(nameof(purse));
            _barracks = barracks ?? throw new ArgumentNullException(nameof(barracks));
        }

        public void Spend(RivalWorld world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            RivalEconomySettings economy = world.Settings.Economy;
            if (TryRepair(world, economy) || TryRecruit(economy))
            {
                return;
            }

            TryFortify(world, economy);
        }

        private bool TryRepair(RivalWorld world, RivalEconomySettings economy)
        {
            ClaimedHouse rundown = world.Surroundings.Houses.OwnHouses.Houses
                .Where(house => house.IsAlive && house.Maintenance < economy.RepairBelowMaintenance)
                .OrderBy(house => house.Maintenance)
                .FirstOrDefault();
            return rundown != null && _purse.Repair.TryRepair(rundown);
        }

        private bool TryRecruit(RivalEconomySettings economy)
        {
            return _barracks.LivingUnits < economy.TargetSquadSize && _barracks.TryRecruit() == RecruitResult.Recruited;
        }

        private bool TryFortify(RivalWorld world, RivalEconomySettings economy)
        {
            ClaimedHouse home = world.Surroundings.Houses.OwnBase;
            if (home == null)
            {
                return false;
            }

            int spendable = _purse.Wallet.Balance - economy.ReserveMoney;
            FortificationDefinition pick = _purse.Shop.Catalogue
                .Where(definition => definition.CostMoney <= spendable)
                .Where(definition => _purse.Shop.Check(home, definition) == PurchaseResult.Built)
                .OrderBy(definition => definition.CostMoney)
                .FirstOrDefault();
            return pick != null && _purse.Shop.TryBuy(home, pick) == PurchaseResult.Built;
        }
    }
}
