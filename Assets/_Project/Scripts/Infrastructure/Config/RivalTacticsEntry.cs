using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>tactics</c> section of <c>RivalAi.json</c>. Defaults match a new <see cref="RivalTacticsSettings"/>.</summary>
    [Serializable]
    public sealed class RivalTacticsEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float retreatBelowHealthFraction = RivalTacticsSettings.DefaultRetreatBelowHealthFraction;
        [SerializeField] private float coverSearchRadiusMetres = RivalTacticsSettings.DefaultCoverSearchRadiusMetres;
        [SerializeField] private float rescueSearchRadiusMetres = RivalTacticsSettings.DefaultRescueSearchRadiusMetres;
        [SerializeField] private float rejoinAboveHealthFraction = RivalTacticsSettings.DefaultRejoinAboveHealthFraction;
        [SerializeField] private float lastStandHillProgress = RivalTacticsSettings.DefaultLastStandHillProgress;

        public RivalTacticsSettings ToSettings()
        {
            try
            {
                return new RivalTacticsSettings()
                    .WithRetreat(retreatBelowHealthFraction)
                    .WithCoverSearch(coverSearchRadiusMetres)
                    .WithLastStand(lastStandHillProgress)
                    .WithRejoin(rejoinAboveHealthFraction)
                    .WithRescueSearch(rescueSearchRadiusMetres);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"tactics: {exception.Message}", exception);
            }
        }
    }
}
