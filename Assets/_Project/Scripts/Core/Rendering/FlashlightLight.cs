using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// What lights a dark house in the evening instead of the lantern: a flashlight, and a faint glow round each soldier
    /// that keeps them readable from the high camera. The defaults suit the blue hour's exposure.
    /// </summary>
    public sealed class FlashlightLight
    {
        public const float DefaultCandela = 600000f;
        public const float DefaultRangeMetres = 14f;
        public const float DefaultTemperatureKelvin = 3600f;
        public const float DefaultConeDegrees = 74f;
        public const float DefaultInnerConeShare = 0.4f;
        public const float DefaultTiltDownDegrees = 15f;
        public const float DefaultLensNits = 60000f;
        public const float DefaultGlowCandela = 26000f;
        public const float DefaultGlowRangeMetres = 5f;
        public const float DefaultGlowTemperatureKelvin = 4500f;
        public const float DefaultFindGlowCandela = 30000f;
        public const float DefaultFindGlowRangeMetres = 3f;
        public const float DefaultFindGlowTemperatureKelvin = 5200f;
        private const float MaxTiltDegrees = 90f;

        public FlashlightLight(SpotBeam beam, float tiltDownDegrees, float lensNits)
        {
            Beam = beam ?? throw new ArgumentNullException(nameof(beam));
            if (!(tiltDownDegrees >= 0f) || tiltDownDegrees > MaxTiltDegrees)
            {
                throw new ArgumentOutOfRangeException(nameof(tiltDownDegrees), tiltDownDegrees, $"Must be between 0 and {MaxTiltDegrees}.");
            }

            LightingPreset.RequireNonNegative(lensNits, nameof(lensNits));
            TiltDownDegrees = tiltDownDegrees;
            LensNits = lensNits;
        }

        public static FlashlightLight Default { get; } = new FlashlightLight(
            new SpotBeam(new LampLight(DefaultCandela, DefaultRangeMetres, DefaultTemperatureKelvin), DefaultConeDegrees, DefaultInnerConeShare),
            DefaultTiltDownDegrees,
            DefaultLensNits);

        public SpotBeam Beam { get; }

        /// <summary>How far a held flashlight points below the horizon.</summary>
        public float TiltDownDegrees { get; }

        /// <summary>Brightness of the flashlight's own glass.</summary>
        public float LensNits { get; }

        /// <summary>The faint light round a soldier indoors, with or without a flashlight.</summary>
        public LampLight SoldierGlow { get; private set; } = new LampLight(DefaultGlowCandela, DefaultGlowRangeMetres, DefaultGlowTemperatureKelvin);

        /// <summary>The soft light over something important that lies in plain sight.</summary>
        public LampLight FindGlow { get; private set; } = new LampLight(DefaultFindGlowCandela, DefaultFindGlowRangeMetres, DefaultFindGlowTemperatureKelvin);

        public FlashlightLight WithSoldierGlow(LampLight glow)
        {
            return new FlashlightLight(Beam, TiltDownDegrees, LensNits)
            {
                SoldierGlow = glow ?? throw new ArgumentNullException(nameof(glow)),
                FindGlow = FindGlow
            };
        }

        public FlashlightLight WithFindGlow(LampLight glow)
        {
            return new FlashlightLight(Beam, TiltDownDegrees, LensNits)
            {
                SoldierGlow = SoldierGlow,
                FindGlow = glow ?? throw new ArgumentNullException(nameof(glow))
            };
        }
    }
}
