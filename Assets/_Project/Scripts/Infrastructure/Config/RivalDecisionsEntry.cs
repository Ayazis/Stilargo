using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>decisions</c> section of <c>RivalAi.json</c>. Defaults match a new <see cref="RivalDecisionSettings"/>.</summary>
    [Serializable]
    public sealed class RivalDecisionsEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float reconsiderSeconds = RivalDecisionSettings.DefaultReconsiderSeconds;
        [SerializeField] private float minCommitSeconds = RivalDecisionSettings.DefaultMinCommitSeconds;
        [SerializeField] private float switchMargin = RivalDecisionSettings.DefaultSwitchMargin;
        [SerializeField] private float enemyMemorySeconds = RivalDecisionSettings.DefaultEnemyMemorySeconds;
        [SerializeField] private float threatRadiusMetres = RivalDecisionSettings.DefaultThreatRadiusMetres;
        [SerializeField] private float attackRatio = RivalDecisionSettings.DefaultAttackRatio;
        [SerializeField] private float regroupRatio = RivalDecisionSettings.DefaultRegroupRatio;

        public RivalDecisionSettings ToSettings()
        {
            try
            {
                return new RivalDecisionSettings()
                    .WithTiming(reconsiderSeconds, minCommitSeconds, switchMargin)
                    .WithAwareness(enemyMemorySeconds, threatRadiusMetres)
                    .WithOdds(attackRatio, regroupRatio);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"decisions: {exception.Message}", exception);
            }
        }
    }
}
