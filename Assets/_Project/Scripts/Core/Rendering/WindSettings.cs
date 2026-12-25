using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>How trees, shrubs and reeds sway and leaves flutter, loaded from <c>Wind.json</c>.</summary>
    public sealed class WindSettings
    {
        public const float DefaultSwayDegrees = 0.8f;
        public const float DefaultPeriodSeconds = 3.5f;
        public const float DefaultGustShare = 0.5f;
        public const float DefaultGustPeriodSeconds = 11f;
        public const float DefaultLeafFlutterCentimetres = 4f;
        public const float DefaultLeafFlutterPeriodSeconds = 0.9f;
        public const float DefaultSwayReachMetres = 90f;
        private const float MaxSwayDegrees = 10f;
        private const float MaxLeafFlutterCentimetres = 50f;
        private const float MaxShare = 1f;

        public bool IsEnabled { get; private set; } = true;

        /// <summary>Largest lean of a plant from upright, in degrees.</summary>
        public float SwayDegrees { get; private set; } = DefaultSwayDegrees;

        /// <summary>Plants further from the camera than this stand still; their sway would be a pixel or two.</summary>
        public float SwayReachMetres { get; private set; } = DefaultSwayReachMetres;

        /// <summary>Time of one back-and-forth sway.</summary>
        public float PeriodSeconds { get; private set; } = DefaultPeriodSeconds;

        /// <summary>Share of the sway that comes from slow gusts (0–1); the rest is the steady rocking.</summary>
        public float GustShare { get; private set; } = DefaultGustShare;

        public float GustPeriodSeconds { get; private set; } = DefaultGustPeriodSeconds;

        /// <summary>How far the tip of a leafy twig moves from rest, in centimetres; 0 keeps the leaves still.</summary>
        public float LeafFlutterCentimetres { get; private set; } = DefaultLeafFlutterCentimetres;

        /// <summary>Time of one flutter of a twig.</summary>
        public float LeafFlutterPeriodSeconds { get; private set; } = DefaultLeafFlutterPeriodSeconds;

        public WindSettings Disabled()
        {
            IsEnabled = false;
            return this;
        }

        public WindSettings WithSway(float swayDegrees, float periodSeconds)
        {
            if (!(swayDegrees >= 0f) || swayDegrees > MaxSwayDegrees)
            {
                throw new ArgumentOutOfRangeException(nameof(swayDegrees), swayDegrees, $"Must be between 0 and {MaxSwayDegrees}.");
            }

            SwayDegrees = swayDegrees;
            PeriodSeconds = RequirePositive(periodSeconds, nameof(periodSeconds));
            return this;
        }

        public WindSettings WithSwayReach(float metres)
        {
            SwayReachMetres = RequirePositive(metres, nameof(metres));
            return this;
        }

        public WindSettings WithGusts(float share, float periodSeconds)
        {
            if (!(share >= 0f) || share > MaxShare)
            {
                throw new ArgumentOutOfRangeException(nameof(share), share, $"Must be between 0 and {MaxShare}.");
            }

            GustShare = share;
            GustPeriodSeconds = RequirePositive(periodSeconds, nameof(periodSeconds));
            return this;
        }

        public WindSettings WithLeafFlutter(float centimetres, float periodSeconds)
        {
            if (!(centimetres >= 0f) || centimetres > MaxLeafFlutterCentimetres)
            {
                throw new ArgumentOutOfRangeException(nameof(centimetres), centimetres, $"Must be between 0 and {MaxLeafFlutterCentimetres}.");
            }

            LeafFlutterCentimetres = centimetres;
            LeafFlutterPeriodSeconds = RequirePositive(periodSeconds, nameof(periodSeconds));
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
