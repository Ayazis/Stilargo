namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The <c>economy</c> section of <c>RivalAi.json</c>: how big the rival wants to grow and how it spends. Costs
    /// themselves come from the same files as the player's, so the rival pays what the player pays.
    /// </summary>
    public sealed class RivalEconomySettings
    {
        public const int DefaultTargetSquadSize = 8;
        public const int DefaultTargetHouseCount = 2;
        public const int DefaultMaxHouseCount = 5;
        public const float DefaultClaimRadiusMetres = 60f;
        public const int DefaultComfortMoney = 150;
        public const int DefaultReserveMoney = 20;
        public const float DefaultRepairBelowMaintenance = 0.6f;

        /// <summary>The rival recruits until this many of its soldiers are alive.</summary>
        public int TargetSquadSize { get; private set; } = DefaultTargetSquadSize;

        /// <summary>The rival claims empty buildings until it owns this many houses.</summary>
        public int TargetHouseCount { get; private set; } = DefaultTargetHouseCount;

        /// <summary>The rival only claims empty buildings this close to its home.</summary>
        public float ClaimRadiusMetres { get; private set; } = DefaultClaimRadiusMetres;

        /// <summary>Above this balance the rival no longer feels the need to scavenge.</summary>
        public int ComfortMoney { get; private set; } = DefaultComfortMoney;

        /// <summary>Money the rival keeps back when it buys fortifications, so a recruit or repair stays affordable.</summary>
        public int ReserveMoney { get; private set; } = DefaultReserveMoney;

        /// <summary>The rival repairs a house once its upkeep times health share drops below this.</summary>
        public float RepairBelowMaintenance { get; private set; } = DefaultRepairBelowMaintenance;

        public RivalEconomySettings WithGrowth(int targetSquadSize, int targetHouseCount, float claimRadiusMetres)
        {
            TargetSquadSize = RivalSettingGuard.AtLeast(targetSquadSize, 1, nameof(targetSquadSize));
            TargetHouseCount = RivalSettingGuard.AtLeast(targetHouseCount, 0, nameof(targetHouseCount));
            ClaimRadiusMetres = RivalSettingGuard.Positive(claimRadiusMetres, nameof(claimRadiusMetres));
            return this;
        }

        /// <summary>
        /// With money to spare the rival claims houses beyond its target, but never more than this, so its income
        /// does not snowball and it still has reason to fight for the hill.
        /// </summary>
        public int MaxHouseCount { get; private set; } = DefaultMaxHouseCount;

        public RivalEconomySettings WithMaxHouseCount(int houses)
        {
            MaxHouseCount = RivalSettingGuard.AtLeast(houses, 0, nameof(houses));
            return this;
        }

        public RivalEconomySettings WithSpending(int comfortMoney, int reserveMoney, float repairBelowMaintenance)
        {
            ComfortMoney = RivalSettingGuard.AtLeast(comfortMoney, 1, nameof(comfortMoney));
            ReserveMoney = RivalSettingGuard.AtLeast(reserveMoney, 0, nameof(reserveMoney));
            RepairBelowMaintenance = RivalSettingGuard.Fraction(repairBelowMaintenance, nameof(repairBelowMaintenance));
            return this;
        }
    }
}
