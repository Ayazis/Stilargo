using System;

namespace Stilargo.Core.Audio
{
    /// <summary>When the recurring sounds of the world play: footsteps, cries, groans and the ambience.</summary>
    public sealed class SoundscapeSettings
    {
        public const float DefaultStrideMetres = 1.2f;
        public const float DefaultMutantStrideMetres = 0.9f;
        public const float DefaultHurtCooldownSeconds = 1.2f;
        public const float DefaultGrowlMinSeconds = 6f;
        public const float DefaultGrowlMaxSeconds = 18f;
        public const float DefaultAmbientMinSeconds = 14f;
        public const float DefaultAmbientMaxSeconds = 40f;

        public float StrideMetres { get; private set; } = DefaultStrideMetres;

        public float MutantStrideMetres { get; private set; } = DefaultMutantStrideMetres;

        /// <summary>The shortest time between two cries of pain from one body.</summary>
        public float HurtCooldownSeconds { get; private set; } = DefaultHurtCooldownSeconds;

        public SecondsRange GrowlInterval { get; private set; } = new SecondsRange(DefaultGrowlMinSeconds, DefaultGrowlMaxSeconds);

        public SecondsRange AmbientInterval { get; private set; } = new SecondsRange(DefaultAmbientMinSeconds, DefaultAmbientMaxSeconds);

        public SoundscapeSettings WithStrides(float soldierMetres, float mutantMetres)
        {
            StrideMetres = RequirePositive(soldierMetres, nameof(soldierMetres));
            MutantStrideMetres = RequirePositive(mutantMetres, nameof(mutantMetres));
            return this;
        }

        public SoundscapeSettings WithHurtCooldown(float seconds)
        {
            HurtCooldownSeconds = RequirePositive(seconds, nameof(seconds));
            return this;
        }

        public SoundscapeSettings WithIntervals(SecondsRange growl, SecondsRange ambient)
        {
            GrowlInterval = growl ?? throw new ArgumentNullException(nameof(growl));
            AmbientInterval = ambient ?? throw new ArgumentNullException(nameof(ambient));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}
