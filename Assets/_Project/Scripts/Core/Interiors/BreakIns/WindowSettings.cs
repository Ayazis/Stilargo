using System;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>
    /// The <c>windows</c> part of <c>Pharmacy.json</c>: how long windows hold and how mutants pick one. How hard and how
    /// loudly they are bashed, and what boarding up costs, comes from the doors' settings.
    /// </summary>
    public sealed class WindowSettings
    {
        public const float DefaultHitPoints = 25f;
        public const float DefaultBarricadeHitPoints = 700f;
        public const float DefaultClimberShare = 0f;
        public const float DefaultClimbSeconds = 2f;
        public const float DefaultClimbNoiseMetres = 5f;
        public const float DefaultBoardedDetourMetres = 4f;
        public const float DefaultCrowdDetourMetres = 3f;
        public const float DefaultSoldierDetourMetres = 2f;

        /// <summary>Damage the old frame takes before a mutant can climb through.</summary>
        public float HitPoints { get; private set; } = DefaultHitPoints;

        /// <summary>Damage the planks over a window absorb before the window takes any.</summary>
        public float BarricadeHitPoints { get; private set; } = DefaultBarricadeHitPoints;

        /// <summary>The share of the mutants that goes for windows as well as doors, 0 to 1. To the others windows are walls.</summary>
        public float ClimberShare { get; private set; } = DefaultClimberShare;

        /// <summary>How long climbing over the sill takes.</summary>
        public float ClimbSeconds { get; private set; } = DefaultClimbSeconds;

        /// <summary>How far a soldier climbing through is heard.</summary>
        public float ClimbNoiseMetres { get; private set; } = DefaultClimbNoiseMetres;

        /// <summary>How much further a mutant walks to a way in without planks once it stands before one that has them.</summary>
        public float BoardedDetourMetres { get; private set; } = DefaultBoardedDetourMetres;

        /// <summary>How much further a mutant walks for each other one that is already at a way in.</summary>
        public float CrowdDetourMetres { get; private set; } = DefaultCrowdDetourMetres;

        /// <summary>How much further a soldier walks to a door before climbing in or out through a window instead.</summary>
        public float SoldierDetourMetres { get; private set; } = DefaultSoldierDetourMetres;

        public WindowSettings WithSoldierDetour(float detourMetres)
        {
            SoldierDetourMetres = RequireNotNegative(detourMetres, nameof(detourMetres));
            return this;
        }

        public WindowSettings WithStrength(float hitPoints, float barricadeHitPoints)
        {
            HitPoints = RequirePositive(hitPoints, nameof(hitPoints));
            BarricadeHitPoints = RequirePositive(barricadeHitPoints, nameof(barricadeHitPoints));
            return this;
        }

        public WindowSettings WithClimbing(float share, float seconds)
        {
            ClimberShare = share >= 0f && share <= 1f ? share : throw new ArgumentOutOfRangeException(nameof(share), share, "Must be between 0 and 1.");
            ClimbSeconds = RequirePositive(seconds, nameof(seconds));
            return this;
        }

        public WindowSettings WithClimbNoise(float metres)
        {
            ClimbNoiseMetres = RequirePositive(metres, nameof(metres));
            return this;
        }

        public WindowSettings WithDetours(float boardedMetres, float crowdMetres)
        {
            BoardedDetourMetres = RequireNotNegative(boardedMetres, nameof(boardedMetres));
            CrowdDetourMetres = RequireNotNegative(crowdMetres, nameof(crowdMetres));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
        }

        private static float RequireNotNegative(float value, string name)
        {
            return value >= 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be zero or positive.");
        }
    }
}
