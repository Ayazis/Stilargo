using System;

namespace Stilargo.Core.City.Growth
{
    /// <summary>How far climbing plants have taken the town's houses, loaded from <c>Climbers.json</c>.</summary>
    public sealed class ClimberSettings
    {
        public const float DefaultHeavyShare = 0.5f;
        public const float DefaultLightShare = 0.33f;
        public const float DefaultHeavyCover = 0.45f;
        public const float DefaultLightCover = 0.16f;
        public const float DefaultOpeningClearanceMetres = 0.25f;
        private const float MostCover = 0.6f;

        public bool IsEnabled { get; private set; } = true;

        /// <summary>The share of houses that are heavily grown; the rest after the light ones stays almost bare.</summary>
        public float HeavyShare { get; private set; } = DefaultHeavyShare;

        public float LightShare { get; private set; } = DefaultLightShare;

        /// <summary>The share of a heavily grown house's bare wall that is covered. More than half reads as a hedge.</summary>
        public float HeavyCover { get; private set; } = DefaultHeavyCover;

        public float LightCover { get; private set; } = DefaultLightCover;

        /// <summary>Kept clear round windows and doors.</summary>
        public float OpeningClearanceMetres { get; private set; } = DefaultOpeningClearanceMetres;

        public ClimberSettings Enabled(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public ClimberSettings OnHouses(float heavyShare, float lightShare)
        {
            RequireShare(heavyShare, 1f, nameof(heavyShare));
            RequireShare(lightShare, 1f - heavyShare, nameof(lightShare));
            HeavyShare = heavyShare;
            LightShare = lightShare;
            return this;
        }

        public ClimberSettings Covering(float heavyCover, float lightCover)
        {
            RequireShare(heavyCover, MostCover, nameof(heavyCover));
            RequireShare(lightCover, MostCover, nameof(lightCover));
            HeavyCover = heavyCover;
            LightCover = lightCover;
            return this;
        }

        public ClimberSettings KeepingClear(float openingMetres)
        {
            LimitOf(openingMetres >= 0f && !float.IsInfinity(openingMetres), nameof(openingMetres), openingMetres, "Must be zero or more.");
            OpeningClearanceMetres = openingMetres;
            return this;
        }

        private static void RequireShare(float value, float most, string name)
        {
            LimitOf(value >= 0f && value <= most, name, value, $"Must be between 0 and {most}.");
        }

        private static void LimitOf(bool isValid, string name, float value, string rule)
        {
            if (!isValid)
            {
                throw new ArgumentOutOfRangeException(name, value, rule);
            }
        }
    }
}
