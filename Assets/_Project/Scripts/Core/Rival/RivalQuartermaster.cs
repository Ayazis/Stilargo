using System;
using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Training;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Spends the rival's money by the player's prices. Each decision it recruits (by need, see <see cref="RivalRecruitChoice"/>) if the squad is below its target
    /// size, keeps a rear house training when it has enough houses, and also makes one other purchase: a repair of a run-down house, else a fortification (base first,
    /// cheapest first, keeping a reserve), else, with money above the comfort level, an extra soldier.
    /// </summary>
    public sealed class RivalQuartermaster : IRivalSpender
    {
        private readonly RivalPurse _purse;
        private readonly RivalRecruitChoice _recruits;
        private RivalTrainingPlan _training;

        public RivalQuartermaster(RivalPurse purse, Barracks barracks)
        {
            _purse = purse ?? throw new ArgumentNullException(nameof(purse));
            _recruits = new RivalRecruitChoice(barracks ?? throw new ArgumentNullException(nameof(barracks)));
        }

        /// <summary>Lets the rival set a rear house to train its soldiers once it holds enough houses.</summary>
        public RivalQuartermaster WithTraining(TrainingGrounds grounds)
        {
            _training = new RivalTrainingPlan(grounds ?? throw new ArgumentNullException(nameof(grounds)));
            return this;
        }

        public void Spend(RivalWorld world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            RivalEconomySettings economy = world.Settings.Economy;

            // Replacing soldiers never waits behind repairs: with many houses one always needs work, and a squad
            // that is not replaced dwindles until it loses.
            bool hasRecruited = TryRecruit(world, economy);
            if (_training != null)
            {
                _training.Update(world);
            }

            if (TryRepair(world, economy) || TryFortify(world, economy) || hasRecruited)
            {
                return;
            }

            TryRecruitWithSurplus(world, economy);
        }

        // Once every house is fortified, money above the comfort level buys more soldiers, up to the barracks' limit.
        private bool TryRecruitWithSurplus(RivalWorld world, RivalEconomySettings economy)
        {
            return _purse.Wallet.Balance >= economy.ComfortMoney && _recruits.TryRecruit(world) == RecruitResult.Recruited;
        }

        private bool TryRepair(RivalWorld world, RivalEconomySettings economy)
        {
            ClaimedHouse rundown = world.Surroundings.Houses.OwnHouses.Houses
                .Where(house => house.IsAlive && house.Maintenance < economy.RepairBelowMaintenance)
                .OrderBy(house => house.Maintenance)
                .FirstOrDefault();
            return rundown != null && _purse.Repair.TryRepair(rundown);
        }

        private bool TryRecruit(RivalWorld world, RivalEconomySettings economy)
        {
            return _recruits.Barracks.LivingUnits < economy.TargetSquadSize && _recruits.TryRecruit(world) == RecruitResult.Recruited;
        }

        // The base first, then the other houses in the order they were claimed.
        private bool TryFortify(RivalWorld world, RivalEconomySettings economy)
        {
            return world.Surroundings.Houses.OwnHouses.Houses
                .Where(house => house.IsAlive)
                .Any(house => TryFortify(house, economy));
        }

        private bool TryFortify(ClaimedHouse house, RivalEconomySettings economy)
        {
            int spendable = _purse.Wallet.Balance - economy.ReserveMoney;
            FortificationDefinition pick = _purse.Shop.Catalogue
                .Where(definition => definition.CostMoney <= spendable)
                .Where(definition => _purse.Shop.Check(house, definition) == PurchaseResult.Built)
                .OrderBy(definition => definition.CostMoney)
                .FirstOrDefault();
            return pick != null && _purse.Shop.TryBuy(house, pick) == PurchaseResult.Built;
        }
    }
}
