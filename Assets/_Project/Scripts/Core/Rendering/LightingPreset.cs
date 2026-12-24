using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// One mood a match can be lit with (<c>Lighting.json</c> → <c>presets</c>): where the sun stands, its colour and
    /// strength, an optional shadowless fill light, the exposure compensation, the air and the colour grade.
    /// </summary>
    public sealed class LightingPreset
    {
        public const float MinSunPitchDegrees = 1f;
        public const float MaxSunPitchDegrees = 90f;
        public const float MinTemperatureKelvin = 1500f;
        public const float MaxTemperatureKelvin = 20000f;
        public const float MaxExposureCompensationEv = 3f;

        public LightingPreset(string name, SunLight sun, FillLight fill, float exposureCompensationEv)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A lighting preset needs a name.", nameof(name));
            }

            if (!(Math.Abs(exposureCompensationEv) <= MaxExposureCompensationEv))
            {
                throw new ArgumentOutOfRangeException(nameof(exposureCompensationEv), exposureCompensationEv,
                    $"Must be between -{MaxExposureCompensationEv} and {MaxExposureCompensationEv}.");
            }

            Name = name;
            Sun = sun ?? throw new ArgumentNullException(nameof(sun));
            Fill = fill ?? throw new ArgumentNullException(nameof(fill));
            ExposureCompensationEv = exposureCompensationEv;
        }

        public string Name { get; }

        public SunLight Sun { get; }

        public FillLight Fill { get; }

        /// <summary>Replaces the volume's exposure compensation (the scene's own is 0.2 EV); overcast presets brighten the frame a little.</summary>
        public float ExposureCompensationEv { get; }

        /// <summary>Fog, light shafts and clouds; clear air until <see cref="WithAtmosphere"/> is called.</summary>
        public SkyAtmosphere Atmosphere { get; private set; } = SkyAtmosphere.Clear;

        /// <summary>The colour grade; the scene's own until <see cref="WithGrade"/> is called.</summary>
        public ColorGrade Grade { get; private set; } = ColorGrade.Default;

        /// <summary>Whether a match that draws a random preset may draw this one.</summary>
        public bool IsPickedAtRandom { get; private set; } = true;

        /// <summary>Keeps the preset out of random matches; it is only used when asked for by name.</summary>
        public LightingPreset LeftOutOfRandom()
        {
            IsPickedAtRandom = false;
            return this;
        }

        public LightingPreset WithAtmosphere(SkyAtmosphere atmosphere)
        {
            Atmosphere = atmosphere ?? throw new ArgumentNullException(nameof(atmosphere));
            return this;
        }

        /// <summary>Lamps, lit windows, dusk sky and haze; null for a daylight preset.</summary>
        public EveningLight Evening { get; private set; }

        public bool IsEvening => Evening != null;

        /// <param name="evening">Null makes it daylight again.</param>
        public LightingPreset WithEvening(EveningLight evening)
        {
            Evening = evening;
            return this;
        }

        public LightingPreset WithGrade(ColorGrade grade)
        {
            Grade = grade ?? throw new ArgumentNullException(nameof(grade));
            return this;
        }

        internal static void RequireTemperature(float kelvin, string name)
        {
            if (!(kelvin >= MinTemperatureKelvin) || kelvin > MaxTemperatureKelvin)
            {
                throw new ArgumentOutOfRangeException(name, kelvin, $"Must be between {MinTemperatureKelvin} and {MaxTemperatureKelvin} K.");
            }
        }

        internal static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be zero or a positive number.");
            }
        }
    }
}
