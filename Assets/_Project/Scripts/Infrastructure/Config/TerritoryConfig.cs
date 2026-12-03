using System;
using Stilargo.Core.Territory;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Territory.json</c>. Defaults match a new <see cref="TerritorySettings"/>.</summary>
    [Serializable]
    public sealed class TerritoryConfig
    {
        public const string FileName = "Territory.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float blockLinkGapMetres = TerritorySettings.DefaultBlockLinkGapMetres;
        [SerializeField] private float fullBlockDamageMultiplier = TerritorySettings.DefaultFullBlockDamageMultiplier;
        [SerializeField] private float fullBlockSightBonusMetres = TerritorySettings.DefaultFullBlockSightBonusMetres;
        [SerializeField] private float isolatedIncomeMultiplier = TerritorySettings.DefaultIsolatedIncomeMultiplier;
        [SerializeField] private float fullBlockIncomeBonusFraction = TerritorySettings.DefaultFullBlockIncomeBonusFraction;
        [SerializeField] private float cornerIncomeMultiplier = TerritorySettings.DefaultCornerIncomeMultiplier;
        [SerializeField] private LandmarksEntry landmarks = new LandmarksEntry();

        public static TerritorySettings Load()
        {
            return ConfigFile.Read<TerritoryConfig>(FileName).ToSettings();
        }

        public TerritorySettings ToSettings()
        {
            try
            {
                return new TerritorySettings()
                    .WithBlockLinkGap(blockLinkGapMetres)
                    .WithFullBlockBonus(fullBlockDamageMultiplier, fullBlockSightBonusMetres)
                    .WithIsolatedIncome(isolatedIncomeMultiplier)
                    .WithLocationIncome(fullBlockIncomeBonusFraction, cornerIncomeMultiplier)
                    .WithLandmarks(landmarks.ToSettings());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
