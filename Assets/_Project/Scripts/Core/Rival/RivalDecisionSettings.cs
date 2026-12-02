namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The <c>decisions</c> section of <c>RivalAi.json</c>: how often the rival weighs its strategies, how long it
    /// sticks to one, how long it remembers what it saw and how it judges the odds of a fight.
    /// </summary>
    public sealed class RivalDecisionSettings
    {
        public const float DefaultReconsiderSeconds = 1f;
        public const float DefaultMinCommitSeconds = 8f;
        public const float DefaultSwitchMargin = 0.1f;
        public const float DefaultEnemyMemorySeconds = 30f;
        public const float DefaultThreatRadiusMetres = 25f;
        public const float DefaultAttackRatio = 1.2f;
        public const float DefaultRegroupRatio = 0.5f;

        /// <summary>Seconds between two looks at the strategy scores; spending is decided at the same pace.</summary>
        public float ReconsiderSeconds { get; private set; } = DefaultReconsiderSeconds;

        /// <summary>The least time a strategy runs before a better one may replace it, unless it has nothing left to do.</summary>
        public float MinCommitSeconds { get; private set; } = DefaultMinCommitSeconds;

        /// <summary>How much higher another strategy must score before the rival switches, so it doesn't flip-flop.</summary>
        public float SwitchMargin { get; private set; } = DefaultSwitchMargin;

        /// <summary>How long a player unit that went out of sight is still believed to be where it was seen.</summary>
        public float EnemyMemorySeconds { get; private set; } = DefaultEnemyMemorySeconds;

        /// <summary>Player units this close to a place count as a threat to it, e.g. to the hill or a rival house.</summary>
        public float ThreatRadiusMetres { get; private set; } = DefaultThreatRadiusMetres;

        /// <summary>How many times the known enemy strength the rival wants before it attacks with full confidence.</summary>
        public float AttackRatio { get; private set; } = DefaultAttackRatio;

        /// <summary>Below this share of the known enemy strength the rival pulls back home to regroup.</summary>
        public float RegroupRatio { get; private set; } = DefaultRegroupRatio;

        public RivalDecisionSettings WithTiming(float reconsiderSeconds, float minCommitSeconds, float switchMargin)
        {
            ReconsiderSeconds = RivalSettingGuard.Positive(reconsiderSeconds, nameof(reconsiderSeconds));
            MinCommitSeconds = RivalSettingGuard.NotNegative(minCommitSeconds, nameof(minCommitSeconds));
            SwitchMargin = RivalSettingGuard.NotNegative(switchMargin, nameof(switchMargin));
            return this;
        }

        public RivalDecisionSettings WithAwareness(float enemyMemorySeconds, float threatRadiusMetres)
        {
            EnemyMemorySeconds = RivalSettingGuard.Positive(enemyMemorySeconds, nameof(enemyMemorySeconds));
            ThreatRadiusMetres = RivalSettingGuard.Positive(threatRadiusMetres, nameof(threatRadiusMetres));
            return this;
        }

        public RivalDecisionSettings WithOdds(float attackRatio, float regroupRatio)
        {
            AttackRatio = RivalSettingGuard.Positive(attackRatio, nameof(attackRatio));
            RegroupRatio = RivalSettingGuard.Positive(regroupRatio, nameof(regroupRatio));
            return this;
        }
    }
}
