namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The <c>economy</c> section of <c>RivalAi.json</c>: how big the rival wants to grow and how it spends. Costs
    /// themselves come from the same files as the player's, so the rival pays what the player pays.
    /// </summary>
    public sealed class RivalEconomySettings
    {
        public const int DefaultTargetSquadSize = 8;
        public const float DefaultClaimRadiusMetres = 60f;
        public const int DefaultComfortMoney = 150;
        public const int DefaultReserveMoney = 20;
        public const float DefaultRepairBelowMaintenance = 0.6f;
        public const int DefaultSpecialistSkillLevel = 4;
        public const int DefaultSearchPartySize = 2;

        /// <summary>The rival recruits until this many of its soldiers are alive.</summary>
        public int TargetSquadSize { get; private set; } = DefaultTargetSquadSize;

        /// <summary>The rival only claims buildings this close to its nearest own house, or to its home while it has none.</summary>
        public float ClaimRadiusMetres { get; private set; } = DefaultClaimRadiusMetres;

        /// <summary>Above this balance the rival no longer feels the need to scavenge.</summary>
        public int ComfortMoney { get; private set; } = DefaultComfortMoney;

        /// <summary>Money the rival keeps back when it buys fortifications, so a recruit or repair stays affordable.</summary>
        public int ReserveMoney { get; private set; } = DefaultReserveMoney;

        /// <summary>The rival repairs a house once its upkeep times health share drops below this.</summary>
        public float RepairBelowMaintenance { get; private set; } = DefaultRepairBelowMaintenance;

        public RivalEconomySettings WithGrowth(int targetSquadSize, float claimRadiusMetres)
        {
            TargetSquadSize = RivalSettingGuard.AtLeast(targetSquadSize, 1, nameof(targetSquadSize));
            ClaimRadiusMetres = RivalSettingGuard.Positive(claimRadiusMetres, nameof(claimRadiusMetres));
            return this;
        }

        /// <summary>A soldier at this level or above counts as the squad's specialist in that skill when the rival picks recruits.</summary>
        public int SpecialistSkillLevel { get; private set; } = DefaultSpecialistSkillLevel;

        public RivalEconomySettings WithSpecialistSkillLevel(int level)
        {
            SpecialistSkillLevel = RivalSettingGuard.AtLeast(level, 1, nameof(level));
            return this;
        }

        /// <summary>How many soldiers the rival sends into a building to search and claim it; the rest stay free.</summary>
        public int SearchPartySize { get; private set; } = DefaultSearchPartySize;

        public RivalEconomySettings WithSearchPartySize(int soldiers)
        {
            SearchPartySize = RivalSettingGuard.AtLeast(soldiers, 1, nameof(soldiers));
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
