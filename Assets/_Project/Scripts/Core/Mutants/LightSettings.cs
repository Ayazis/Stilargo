using System;

namespace Stilargo.Core.Mutants
{
    /// <summary>The <c>flashlight</c> part of <c>Pharmacy.json</c>: how much a flashlight gives its bearer away.</summary>
    public sealed class LightSettings
    {
        public const float DefaultVisibilityMultiplier = 1.6f;
        public const float DefaultNoticeRangeMetres = 9f;
        public const float DefaultNoticeSeconds = 0.6f;

        /// <summary>How much more visible a soldier is with the light on; 1 for no difference.</summary>
        public float VisibilityMultiplier { get; private set; } = DefaultVisibilityMultiplier;

        /// <summary>How far away a mutant minds being shone on, also from behind.</summary>
        public float NoticeRangeMetres { get; private set; } = DefaultNoticeRangeMetres;

        /// <summary>How long the light has to be on a mutant before it goes to look; a quick sweep passes.</summary>
        public float NoticeSeconds { get; private set; } = DefaultNoticeSeconds;

        public LightSettings WithVisibility(float multiplier)
        {
            VisibilityMultiplier = multiplier >= 1f && !float.IsInfinity(multiplier)
                ? multiplier
                : throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, "Must be at least 1.");
            return this;
        }

        public LightSettings WithNotice(float rangeMetres, float seconds)
        {
            NoticeRangeMetres = RequirePositive(rangeMetres, nameof(rangeMetres));
            NoticeSeconds = RequirePositive(seconds, nameof(seconds));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
        }
    }
}
