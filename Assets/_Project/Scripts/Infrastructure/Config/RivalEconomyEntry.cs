using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>economy</c> section of <c>RivalAi.json</c>. Defaults match a new <see cref="RivalEconomySettings"/>.</summary>
    [Serializable]
    public sealed class RivalEconomyEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int targetSquadSize = RivalEconomySettings.DefaultTargetSquadSize;
        [SerializeField] private float claimRadiusMetres = RivalEconomySettings.DefaultClaimRadiusMetres;
        [SerializeField] private int comfortMoney = RivalEconomySettings.DefaultComfortMoney;
        [SerializeField] private int reserveMoney = RivalEconomySettings.DefaultReserveMoney;
        [SerializeField] private float repairBelowMaintenance = RivalEconomySettings.DefaultRepairBelowMaintenance;
        [SerializeField] private int specialistSkillLevel = RivalEconomySettings.DefaultSpecialistSkillLevel;
        [SerializeField] private int searchPartySize = RivalEconomySettings.DefaultSearchPartySize;

        public RivalEconomySettings ToSettings()
        {
            try
            {
                return new RivalEconomySettings()
                    .WithGrowth(targetSquadSize, claimRadiusMetres)
                    .WithSpending(comfortMoney, reserveMoney, repairBelowMaintenance)
                    .WithSpecialistSkillLevel(specialistSkillLevel)
                    .WithSearchPartySize(searchPartySize);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"economy: {exception.Message}", exception);
            }
        }
    }
}
