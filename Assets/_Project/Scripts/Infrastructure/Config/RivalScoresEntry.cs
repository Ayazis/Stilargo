using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>scores</c> section of <c>RivalAi.json</c>. Defaults match a new <see cref="RivalScoreSettings"/>.</summary>
    [Serializable]
    public sealed class RivalScoresEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float scavenge = RivalScoreSettings.DefaultScavenge;
        [SerializeField] private float contestHill = RivalScoreSettings.DefaultContestHill;
        [SerializeField] private float contestHillUrgency = RivalScoreSettings.DefaultContestHillUrgency;
        [SerializeField] private float contestHillHolding = RivalScoreSettings.DefaultContestHillHolding;
        [SerializeField] private float contestHillPerMinute = RivalScoreSettings.DefaultContestHillPerMinute;
        [SerializeField] private float raid =RivalScoreSettings.DefaultRaid;
        [SerializeField] private float confiscate = RivalScoreSettings.DefaultConfiscate;
        [SerializeField] private float claimHouse = RivalScoreSettings.DefaultClaimHouse;
        [SerializeField] private float defendHouse = RivalScoreSettings.DefaultDefendHouse;
        [SerializeField] private float regroup = RivalScoreSettings.DefaultRegroup;
        [SerializeField] private float scout = RivalScoreSettings.DefaultScout;

        public RivalScoreSettings ToSettings()
        {
            try
            {
                return new RivalScoreSettings()
                    .WithEconomyScores(scavenge, claimHouse, confiscate)
                    .WithHillScores(contestHill, contestHillUrgency)
                    .WithHillHolding(contestHillHolding)
                    .WithHillPressure(contestHillPerMinute)
                    .WithAttackScores(raid, scout)
                    .WithDefenceScores(defendHouse, regroup);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"scores: {exception.Message}", exception);
            }
        }
    }
}
