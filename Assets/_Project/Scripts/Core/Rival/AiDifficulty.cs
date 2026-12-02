using System;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// How sharp an AI commander is, e.g. easy or hard: multipliers on how often it rethinks, how long it sticks to
    /// a plan, how much better a plan must be before it switches and how long it remembers enemies it saw. It plays
    /// by the same rules and money at every level. 1 keeps the base value from <c>RivalAi.json</c>.
    /// </summary>
    public sealed class AiDifficulty
    {
        public AiDifficulty(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A difficulty needs a name.", nameof(name));
            }

            Name = name;
        }

        public string Name { get; }

        public float ReconsiderSeconds { get; private set; } = 1f;

        public float MinCommitSeconds { get; private set; } = 1f;

        public float SwitchMargin { get; private set; } = 1f;

        public float EnemyMemorySeconds { get; private set; } = 1f;

        public AiDifficulty WithTiming(float reconsiderSeconds, float minCommitSeconds, float switchMargin)
        {
            ReconsiderSeconds = RivalSettingGuard.Positive(reconsiderSeconds, nameof(reconsiderSeconds));
            MinCommitSeconds = RivalSettingGuard.NotNegative(minCommitSeconds, nameof(minCommitSeconds));
            SwitchMargin = RivalSettingGuard.NotNegative(switchMargin, nameof(switchMargin));
            return this;
        }

        public AiDifficulty WithMemory(float enemyMemorySeconds)
        {
            EnemyMemorySeconds = RivalSettingGuard.Positive(enemyMemorySeconds, nameof(enemyMemorySeconds));
            return this;
        }

        /// <summary>
        /// The base decisions with this difficulty's multipliers and the style's attack odds applied; the base stays
        /// as it was.
        /// </summary>
        public RivalDecisionSettings Apply(RivalDecisionSettings decisions, AiStyle style)
        {
            if (decisions == null)
            {
                throw new ArgumentNullException(nameof(decisions));
            }

            if (style == null)
            {
                throw new ArgumentNullException(nameof(style));
            }

            return new RivalDecisionSettings()
                .WithTiming(
                    decisions.ReconsiderSeconds * ReconsiderSeconds,
                    decisions.MinCommitSeconds * MinCommitSeconds,
                    decisions.SwitchMargin * SwitchMargin)
                .WithAwareness(decisions.EnemyMemorySeconds * EnemyMemorySeconds, decisions.ThreatRadiusMetres)
                .WithOdds(decisions.AttackRatio * style.AttackRatio, decisions.RegroupRatio);
        }
    }
}
