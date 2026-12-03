using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>territory</c> section of <c>RivalAi.json</c>. Defaults match a new <see cref="RivalTerritorySettings"/>.</summary>
    [Serializable]
    public sealed class RivalTerritoryEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float blockValue = RivalTerritorySettings.DefaultBlockValue;
        [SerializeField] private float connectionValue = RivalTerritorySettings.DefaultConnectionValue;
        [SerializeField] private float cornerValue = RivalTerritorySettings.DefaultCornerValue;
        [SerializeField] private float landmarkValue = RivalTerritorySettings.DefaultLandmarkValue;
        [SerializeField] private float distancePenaltyPerMetre = RivalTerritorySettings.DefaultDistancePenaltyPerMetre;
        [SerializeField] private float dangerPenaltyPerEnemy = RivalTerritorySettings.DefaultDangerPenaltyPerEnemy;
        [SerializeField] private float lateMatchShare = RivalTerritorySettings.DefaultLateMatchShare;
        [SerializeField] private float behindBoost = RivalTerritorySettings.DefaultBehindBoost;
        [SerializeField] private float aheadBoost = RivalTerritorySettings.DefaultAheadBoost;
        [SerializeField] private float holdHillRadiusMetres = RivalTerritorySettings.DefaultHoldHillRadiusMetres;
        [SerializeField] private int trainingMinHouses = RivalTerritorySettings.DefaultTrainingMinHouses;

        public RivalTerritorySettings ToSettings()
        {
            try
            {
                return new RivalTerritorySettings()
                    .WithValues(blockValue, connectionValue, cornerValue)
                    .WithLandmarkValue(landmarkValue)
                    .WithPenalties(distancePenaltyPerMetre, dangerPenaltyPerEnemy)
                    .WithTimerPlay(lateMatchShare, behindBoost, aheadBoost)
                    .WithHillRadius(holdHillRadiusMetres)
                    .WithTrainingMinHouses(trainingMinHouses);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"territory: {exception.Message}", exception);
            }
        }
    }
}
