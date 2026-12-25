using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// A canal that mirrors the town: the scene is drawn a second time as the water sees it, only while water is in view.
    /// Off, the canal is an HDRP water surface that mirrors what is on screen.
    /// </summary>
    public sealed class CanalMirrorSettings
    {
        public const int DefaultResolutionPercent = 33;
        public const float DefaultStrength = 0.6f;
        public const float DefaultRippleStrength = 1f;
        public const float DefaultDrawDistanceMetres = 160f;
        public const float DefaultDuckweedShare = 0.25f;
        public const float DefaultShallowsMetres = 4f;
        public const float DefaultSkyContrast = 30f;
        public const int MinResolutionPercent = 10;
        public const int MaxResolutionPercent = 100;
        private const float MaxRippleStrength = 4f;
        private const float MaxSkyContrast = 100f;

        public static readonly LinearColor DefaultColor = new LinearColor(0.03f, 0.075f, 0.1f);
        public static readonly CanalMirrorSettings Off = new CanalMirrorSettings(DefaultResolutionPercent, DefaultDrawDistanceMetres) { IsOn = false };

        public CanalMirrorSettings(int resolutionPercent, float drawDistanceMetres)
        {
            if (resolutionPercent < MinResolutionPercent || resolutionPercent > MaxResolutionPercent)
            {
                throw new ArgumentOutOfRangeException(nameof(resolutionPercent), resolutionPercent, $"Must be between {MinResolutionPercent} and {MaxResolutionPercent}.");
            }

            if (!(drawDistanceMetres > 0f) || float.IsInfinity(drawDistanceMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(drawDistanceMetres), drawDistanceMetres, "Must be a positive number.");
            }

            ResolutionPercent = resolutionPercent;
            DrawDistanceMetres = drawDistanceMetres;
        }

        public bool IsOn { get; private set; } = true;

        /// <summary>Size of the mirrored picture against the screen; ripples hide a lower one.</summary>
        public int ResolutionPercent { get; }

        /// <summary>Nothing further away is mirrored.</summary>
        public float DrawDistanceMetres { get; }

        /// <summary>How much of the mirrored light comes back (0–1).</summary>
        public float Strength { get; private set; } = DefaultStrength;

        /// <summary>How far ripples bend the reflection (1 = as on a calm evening).</summary>
        public float RippleStrength { get; private set; } = DefaultRippleStrength;

        /// <summary>Colour of the water itself where it mirrors nothing.</summary>
        public LinearColor Color { get; private set; } = DefaultColor;

        /// <summary>How much of the canal duckweed covers, most of it along the banks (0–1).</summary>
        public float DuckweedShare { get; private set; } = DefaultDuckweedShare;

        /// <summary>How far from either bank the water is shallow and green.</summary>
        public float ShallowsMetres { get; private set; } = DefaultShallowsMetres;

        /// <summary>
        /// How much brighter the sky is low down than overhead, which is what makes waves show from above; 0 for an even sky.
        /// </summary>
        public float SkyContrast { get; private set; } = DefaultSkyContrast;

        public CanalMirrorSettings WithSkyContrast(float contrast)
        {
            if (!(contrast >= 0f) || contrast > MaxSkyContrast)
            {
                throw new ArgumentOutOfRangeException(nameof(contrast), contrast, $"Must be between 0 and {MaxSkyContrast}.");
            }

            SkyContrast = contrast;
            return this;
        }

        public CanalMirrorSettings WithGrowth(float duckweedShare, float shallowsMetres)
        {
            if (!(duckweedShare >= 0f) || duckweedShare > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(duckweedShare), duckweedShare, "Must be between 0 and 1.");
            }

            if (!(shallowsMetres > 0f) || float.IsInfinity(shallowsMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(shallowsMetres), shallowsMetres, "Must be a positive number.");
            }

            DuckweedShare = duckweedShare;
            ShallowsMetres = shallowsMetres;
            return this;
        }

        public CanalMirrorSettings WithLook(float strength, float rippleStrength, LinearColor color)
        {
            if (!(strength >= 0f) || strength > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(strength), strength, "Must be between 0 and 1.");
            }

            if (!(rippleStrength >= 0f) || rippleStrength > MaxRippleStrength)
            {
                throw new ArgumentOutOfRangeException(nameof(rippleStrength), rippleStrength, $"Must be between 0 and {MaxRippleStrength}.");
            }

            Strength = strength;
            RippleStrength = rippleStrength;
            Color = color;
            return this;
        }
    }
}
