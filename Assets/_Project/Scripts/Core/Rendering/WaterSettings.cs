using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Tunable look of the canal and pond water, loaded from <c>Water.json</c>. The canal is a slow river (a broad
    /// agitation band plus fine ripples); the pond is still water with ripples only. The limits are HDRP's own.
    /// </summary>
    public sealed class WaterSettings
    {
        public const float DefaultAbsorptionDistanceMetres = 0.8f;
        public const float DefaultMaxRefractionDistanceMetres = 0.4f;
        public const float DefaultSmoothness = 0.95f;
        public const float DefaultFarSmoothness = 0.85f;
        public const float DefaultAmbientScattering = 0.3f;
        public const float DefaultRippleFadeStartMetres = 150f;
        public const float DefaultRippleFadeDistanceMetres = 300f;
        public const float DefaultMaxTessellationFactor = 0f;
        public const float DefaultCanalAgitationWindSpeedKilometresPerHour = 5f;
        public const float DefaultCanalAgitationRepetitionSizeMetres = 60f;
        public const float DefaultCanalCurrentSpeedKilometresPerHour = 0.5f;
        public const float DefaultCanalRippleWindSpeedKilometresPerHour = 4f;
        public const float DefaultPondRippleWindSpeedKilometresPerHour = 2.5f;

        public const float MaxAbsorptionDistanceMetres = 100f;
        public const float MaxRefractionDistanceLimitMetres = 3.5f;
        public const float MaxTessellationFactorLimit = 10f;
        public const float MaxRippleWindSpeedKilometresPerHour = 15f;
        public const float MaxAgitationWindSpeedKilometresPerHour = 50f;
        public const float MinAgitationRepetitionSizeMetres = 25f;
        public const float MaxAgitationRepetitionSizeMetres = 150f;
        private const float MaxFraction = 1f;

        /// <summary>Murky olive-brown: the colour the water body itself shows when lit.</summary>
        public static readonly LinearColor DefaultScatteringColor = new LinearColor(0.05f, 0.065f, 0.03f);

        /// <summary>Blue is absorbed first, so what lies under the surface turns yellow-brown and then dark.</summary>
        public static readonly LinearColor DefaultRefractionColor = new LinearColor(0.5f, 0.48f, 0.25f);

        public LinearColor ScatteringColor { get; private set; } = DefaultScatteringColor;

        /// <summary>The tint things under the surface take on; channels near 0 are absorbed fastest.</summary>
        public LinearColor RefractionColor { get; private set; } = DefaultRefractionColor;

        /// <summary>How deep the eye sees into the water before the bed has faded into the water colour.</summary>
        public float AbsorptionDistanceMetres { get; private set; } = DefaultAbsorptionDistanceMetres;

        /// <summary>How far the underwater image is bent; more distorts the bed and quay foot more.</summary>
        public float MaxRefractionDistanceMetres { get; private set; } = DefaultMaxRefractionDistanceMetres;

        /// <summary>Smoothness close to the camera; higher gives sharper reflections.</summary>
        public float Smoothness { get; private set; } = DefaultSmoothness;

        /// <summary>Smoothness far from the camera, slightly lower so distant ripples do not sparkle.</summary>
        public float FarSmoothness { get; private set; } = DefaultFarSmoothness;

        /// <summary>How much sky light the water body scatters back (0–1); higher reads lighter and greener.</summary>
        public float AmbientScattering { get; private set; } = DefaultAmbientScattering;

        /// <summary>Ripples start fading this far from the camera; HDRP's automatic fade ends them at about 50 m.</summary>
        public float RippleFadeStartMetres { get; private set; } = DefaultRippleFadeStartMetres;

        public float RippleFadeDistanceMetres { get; private set; } = DefaultRippleFadeDistanceMetres;

        /// <summary>Hardware tessellation of the surface; 0 turns it off (calm water barely moves its vertices).</summary>
        public float MaxTessellationFactor { get; private set; } = DefaultMaxTessellationFactor;

        public bool IsTessellated => MaxTessellationFactor > 0f;

        /// <summary>Wind on the canal's broad waves; low values keep the canal calm.</summary>
        public float CanalAgitationWindSpeedKilometresPerHour { get; private set; } = DefaultCanalAgitationWindSpeedKilometresPerHour;

        /// <summary>Size of the canal's broad wave pattern before it repeats.</summary>
        public float CanalAgitationRepetitionSizeMetres { get; private set; } = DefaultCanalAgitationRepetitionSizeMetres;

        /// <summary>How fast the canal's waves drift along it.</summary>
        public float CanalCurrentSpeedKilometresPerHour { get; private set; } = DefaultCanalCurrentSpeedKilometresPerHour;

        public float CanalRippleWindSpeedKilometresPerHour { get; private set; } = DefaultCanalRippleWindSpeedKilometresPerHour;

        public float PondRippleWindSpeedKilometresPerHour { get; private set; } = DefaultPondRippleWindSpeedKilometresPerHour;

        /// <summary>The canal as a drawn mirror instead of an HDRP water surface; ponds stay HDRP water.</summary>
        public CanalMirrorSettings CanalMirror { get; private set; } = CanalMirrorSettings.Off;

        public WaterSettings WithCanalMirror(CanalMirrorSettings mirror)
        {
            CanalMirror = mirror ?? throw new ArgumentNullException(nameof(mirror));
            return this;
        }

        public WaterSettings WithColors(LinearColor scattering, LinearColor refraction)
        {
            ScatteringColor = scattering;
            RefractionColor = refraction;
            return this;
        }

        public WaterSettings WithClarity(float absorptionDistanceMetres, float maxRefractionDistanceMetres)
        {
            RequirePositive(absorptionDistanceMetres, nameof(absorptionDistanceMetres));
            RequireZeroTo(absorptionDistanceMetres, MaxAbsorptionDistanceMetres, nameof(absorptionDistanceMetres));
            RequireZeroTo(maxRefractionDistanceMetres, MaxRefractionDistanceLimitMetres, nameof(maxRefractionDistanceMetres));
            AbsorptionDistanceMetres = absorptionDistanceMetres;
            MaxRefractionDistanceMetres = maxRefractionDistanceMetres;
            return this;
        }

        public WaterSettings WithSmoothness(float near, float far)
        {
            RequireFraction(near, nameof(near));
            RequireFraction(far, nameof(far));
            Smoothness = near;
            FarSmoothness = far;
            return this;
        }

        public WaterSettings WithAmbientScattering(float amount)
        {
            RequireFraction(amount, nameof(amount));
            AmbientScattering = amount;
            return this;
        }

        public WaterSettings WithRippleFade(float startMetres, float distanceMetres)
        {
            RequireNonNegative(startMetres, nameof(startMetres));
            RequirePositive(distanceMetres, nameof(distanceMetres));
            RippleFadeStartMetres = startMetres;
            RippleFadeDistanceMetres = distanceMetres;
            return this;
        }

        public WaterSettings WithTessellation(float maxFactor)
        {
            RequireZeroTo(maxFactor, MaxTessellationFactorLimit, nameof(maxFactor));
            MaxTessellationFactor = maxFactor;
            return this;
        }

        public WaterSettings WithCanalAgitation(float windSpeedKilometresPerHour, float repetitionSizeMetres, float currentSpeedKilometresPerHour)
        {
            RequireZeroTo(windSpeedKilometresPerHour, MaxAgitationWindSpeedKilometresPerHour, nameof(windSpeedKilometresPerHour));
            if (!(repetitionSizeMetres >= MinAgitationRepetitionSizeMetres) || repetitionSizeMetres > MaxAgitationRepetitionSizeMetres)
            {
                throw new ArgumentOutOfRangeException(nameof(repetitionSizeMetres), repetitionSizeMetres,
                    $"Must be between {MinAgitationRepetitionSizeMetres} and {MaxAgitationRepetitionSizeMetres}.");
            }

            RequireNonNegative(currentSpeedKilometresPerHour, nameof(currentSpeedKilometresPerHour));
            CanalAgitationWindSpeedKilometresPerHour = windSpeedKilometresPerHour;
            CanalAgitationRepetitionSizeMetres = repetitionSizeMetres;
            CanalCurrentSpeedKilometresPerHour = currentSpeedKilometresPerHour;
            return this;
        }

        public WaterSettings WithRippleWinds(float canalKilometresPerHour, float pondKilometresPerHour)
        {
            RequireZeroTo(canalKilometresPerHour, MaxRippleWindSpeedKilometresPerHour, nameof(canalKilometresPerHour));
            RequireZeroTo(pondKilometresPerHour, MaxRippleWindSpeedKilometresPerHour, nameof(pondKilometresPerHour));
            CanalRippleWindSpeedKilometresPerHour = canalKilometresPerHour;
            PondRippleWindSpeedKilometresPerHour = pondKilometresPerHour;
            return this;
        }

        private static void RequireFraction(float value, string name)
        {
            RequireZeroTo(value, MaxFraction, name);
        }

        private static void RequireZeroTo(float value, float max, string name)
        {
            if (!(value >= 0f) || value > max)
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be between 0 and {max}.");
            }
        }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }
        }

        private static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be zero or a positive number.");
            }
        }
    }
}
