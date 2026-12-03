using System;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Tunable values for the AI rival: its squad and movement from the <c>rival</c> section of <c>Hill.json</c>, and
    /// how it decides, spends and fights from <c>RivalAi.json</c>. Defaults match the shipped files; every setter
    /// validates, so an invalid file fails at startup with a clear message.
    /// </summary>
    public sealed class RivalSettings
    {
        public const int DefaultSquadSize = 4;
        public const float DefaultMoveSpeedMetresPerSecond = 3.8f;
        public const float DefaultScavengeReachMetres = 2.5f;
        public const float DefaultScavengeRadiusMetres = 30f;
        public const float DefaultHillSpreadMetres = 2f;
        public const float DefaultArrivalToleranceMetres = 2f;

        /// <summary>How many of the scene's enemy units the rival commands at the start, taken in scene order.</summary>
        public int SquadSize { get; private set; } = DefaultSquadSize;

        public float MoveSpeedMetresPerSecond { get; private set; } = DefaultMoveSpeedMetresPerSecond;

        /// <summary>How close a rival unit must get to a cache to pick it up, or to its home to deliver.</summary>
        public float ScavengeReachMetres { get; private set; } = DefaultScavengeReachMetres;

        /// <summary>
        /// The rival only loots caches this close to its home, so it doesn't walk into the player's base by accident.
        /// </summary>
        public float ScavengeRadiusMetres { get; private set; } = DefaultScavengeRadiusMetres;

        /// <summary>Radius of the circle the squad spreads over around the hill's centre.</summary>
        public float HillSpreadMetres { get; private set; } = DefaultHillSpreadMetres;

        /// <summary>A unit this close to where it is sent counts as already there and gets no new order.</summary>
        public float ArrivalToleranceMetres { get; private set; } = DefaultArrivalToleranceMetres;

        /// <summary>When the rival changes its mind and how it weighs the odds.</summary>
        public RivalDecisionSettings Decisions { get; private set; } = new RivalDecisionSettings();

        /// <summary>How much the rival wants each strategy.</summary>
        public RivalScoreSettings Scores { get; private set; } = new RivalScoreSettings();

        /// <summary>How the rival spends its money and grows.</summary>
        public RivalEconomySettings Economy { get; private set; } = new RivalEconomySettings();

        /// <summary>How single rival units fight.</summary>
        public RivalTacticsSettings Tactics { get; private set; } = new RivalTacticsSettings();

        /// <summary>From the <c>territory</c> section: how buildings are valued and the timer is played.</summary>
        public RivalTerritorySettings Territory { get; private set; } = new RivalTerritorySettings();

        /// <summary>
        /// A copy with its own decisions and scores, so one side's AI can change those without touching the other's.
        /// Economy and tactics stay shared; nothing changes them during a match.
        /// </summary>
        public RivalSettings With(RivalDecisionSettings decisions, RivalScoreSettings scores)
        {
            return new RivalSettings
            {
                SquadSize = SquadSize,
                MoveSpeedMetresPerSecond = MoveSpeedMetresPerSecond,
                ScavengeReachMetres = ScavengeReachMetres,
                ScavengeRadiusMetres = ScavengeRadiusMetres,
                HillSpreadMetres = HillSpreadMetres,
                ArrivalToleranceMetres = ArrivalToleranceMetres,
                Economy = Economy,
                Tactics = Tactics,
                Territory = Territory,
            }
            .WithDecisions(decisions)
            .WithScores(scores);
        }

        public RivalSettings WithSquadSize(int units)
        {
            SquadSize = RivalSettingGuard.AtLeast(units, 1, nameof(units));
            return this;
        }

        public RivalSettings WithMoveSpeed(float metresPerSecond)
        {
            MoveSpeedMetresPerSecond = RivalSettingGuard.Positive(metresPerSecond, nameof(metresPerSecond));
            return this;
        }

        public RivalSettings WithScavengeReach(float metres)
        {
            ScavengeReachMetres = RivalSettingGuard.Positive(metres, nameof(metres));
            return this;
        }

        public RivalSettings WithScavengeRadius(float metres)
        {
            ScavengeRadiusMetres = RivalSettingGuard.Positive(metres, nameof(metres));
            return this;
        }

        public RivalSettings WithHillSpread(float metres)
        {
            HillSpreadMetres = RivalSettingGuard.NotNegative(metres, nameof(metres));
            return this;
        }

        public RivalSettings WithArrivalTolerance(float metres)
        {
            ArrivalToleranceMetres = RivalSettingGuard.Positive(metres, nameof(metres));
            return this;
        }

        public RivalSettings WithDecisions(RivalDecisionSettings decisions)
        {
            Decisions = decisions ?? throw new ArgumentNullException(nameof(decisions));
            return this;
        }

        public RivalSettings WithScores(RivalScoreSettings scores)
        {
            Scores = scores ?? throw new ArgumentNullException(nameof(scores));
            return this;
        }

        public RivalSettings WithEconomy(RivalEconomySettings economy)
        {
            Economy = economy ?? throw new ArgumentNullException(nameof(economy));
            return this;
        }

        public RivalSettings WithTerritory(RivalTerritorySettings territory)
        {
            Territory = territory ?? throw new ArgumentNullException(nameof(territory));
            return this;
        }

        public RivalSettings WithTactics(RivalTacticsSettings tactics)
        {
            Tactics = tactics ?? throw new ArgumentNullException(nameof(tactics));
            return this;
        }
    }
}
