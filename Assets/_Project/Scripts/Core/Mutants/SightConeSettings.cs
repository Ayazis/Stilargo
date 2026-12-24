using System;

namespace Stilargo.Core.Mutants
{
    /// <summary>Tunable numbers for the cones on the floor that show what nearby mutants can see.</summary>
    public sealed class SightConeSettings
    {
        public const bool DefaultIsEnabled = true;
        public const float DefaultShowDistanceMetres = 30f;
        public const int DefaultRaysPerCone = 64;
        public const float DefaultRefreshIntervalSeconds = 0.05f;
        public const float DefaultOpacity = 0.02f;
        public const float DefaultUnnoticedOpacityShare = 0.35f;

        private const int MinRaysPerCone = 8;
        private const int MaxRaysPerCone = 512;

        public bool IsEnabled { get; private set; } = DefaultIsEnabled;

        /// <summary>A mutant's cone shows once one of the player's soldiers is this close to it.</summary>
        public float ShowDistanceMetres { get; private set; } = DefaultShowDistanceMetres;

        /// <summary>Sight lines spread over the view angle; more give straighter edges along walls and cost more.</summary>
        public int RaysPerCone { get; private set; } = DefaultRaysPerCone;

        /// <summary>How often a cone is traced again; zero is every frame.</summary>
        public float RefreshIntervalSeconds { get; private set; } = DefaultRefreshIntervalSeconds;

        /// <summary>How opaque a cone is where the mutant would notice the nearest soldier, 0 to 1.</summary>
        public float Opacity { get; private set; } = DefaultOpacity;

        /// <summary>The share of that opacity left where only someone who doesn't hide would be noticed, 0 to 1.</summary>
        public float UnnoticedOpacityShare { get; private set; } = DefaultUnnoticedOpacityShare;

        public SightConeSettings SwitchedTo(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public SightConeSettings WithShowDistance(float metres)
        {
            if (!(metres > 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, "Show distance must be a positive number.");
            }

            ShowDistanceMetres = metres;
            return this;
        }

        public SightConeSettings WithTracing(int raysPerCone, float refreshIntervalSeconds)
        {
            if (raysPerCone < MinRaysPerCone || raysPerCone > MaxRaysPerCone)
            {
                throw new ArgumentOutOfRangeException(nameof(raysPerCone), raysPerCone, $"Rays per cone must be in [{MinRaysPerCone}, {MaxRaysPerCone}].");
            }

            if (!(refreshIntervalSeconds >= 0f) || float.IsInfinity(refreshIntervalSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(refreshIntervalSeconds), refreshIntervalSeconds, "Refresh interval must be zero or more and finite.");
            }

            RaysPerCone = raysPerCone;
            RefreshIntervalSeconds = refreshIntervalSeconds;
            return this;
        }

        public SightConeSettings WithLook(float opacity, float unnoticedOpacityShare)
        {
            Opacity = RequireFraction(opacity, nameof(opacity));
            UnnoticedOpacityShare = RequireFraction(unnoticedOpacityShare, nameof(unnoticedOpacityShare));
            return this;
        }

        private static float RequireFraction(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be in [0, 1].");
            }

            return value;
        }
    }
}
