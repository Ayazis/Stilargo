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
        public const int MinResolutionPercent = 10;
        public const int MaxResolutionPercent = 100;
        private const float MaxRippleStrength = 4f;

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
