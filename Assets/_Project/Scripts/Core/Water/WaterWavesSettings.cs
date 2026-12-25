using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;

namespace Stilargo.Core.Water
{
    /// <summary>How simulated water moves (<c>WaterWaves.json</c>); only used from <see cref="WaterQuality.High"/> on.</summary>
    public sealed class WaterWavesSettings
    {
        public const float DefaultDepthMetres = 0.8f;
        public const float DefaultDampingPerSecond = 0.25f;
        public const float DefaultRippleDampingSquareMetresPerSecond = 0.0015f;
        public const float DefaultWindowMetres = 96f;
        public const float DefaultHighCellMetres = 0.1f;
        public const float DefaultUltraCellMetres = 0.05f;
        public const float DefaultSlopeStrength = 1.2f;
        public const float DefaultFoamSeconds = 1.6f;
        public const float DefaultDuckweedClosesSeconds = 20f;
        public const float DefaultBoatDraughtMetres = 0.14f;
        public const float DefaultBoatRockingSeconds = 1.7f;
        public const float DefaultBoatRockingDamping = 0.18f;
        public const float DefaultWindWaveHeightMetres = 0.05f;
        public const float DefaultWindWaveLengthMetres = 1.6f;
        public const float DefaultBottleFloatsSeconds = 30f;

        private const float BottleDraughtMetres = 0.02f;
        private const float BottleRockingSeconds = 0.8f;
        private const float BottleRockingDamping = 0.12f;
        private const float MinCellMetres = 0.02f;
        private const float MaxCellMetres = 1f;

        private readonly Dictionary<SplashKind, SplashSettings> _splashes = new Dictionary<SplashKind, SplashSettings>
        {
            { SplashKind.Pebble, new SplashSettings(0.45f, 0.32f).WithSpray(26, 2.9f) },
            { SplashKind.Bottle, new SplashSettings(0.65f, 0.44f).WithSpray(44, 3.4f) },
            { SplashKind.Bullet, new SplashSettings(0.3f, 0.2f).WithSpray(16, 4.2f) }
        };

        /// <summary>Waves much longer than this feel the bottom and run slower.</summary>
        public float DepthMetres { get; private set; } = DefaultDepthMetres;

        /// <summary>How fast every wave dies out; 0.25 leaves over three quarters after a second.</summary>
        public float DampingPerSecond { get; private set; } = DefaultDampingPerSecond;

        /// <summary>Extra damping that grows with the wave's fineness, so ripples die long before broad waves.</summary>
        public float RippleDampingSquareMetresPerSecond { get; private set; } = DefaultRippleDampingSquareMetresPerSecond;

        /// <summary>Length of water simulated round the view; longer waters lie still beyond it.</summary>
        public float WindowMetres { get; private set; } = DefaultWindowMetres;

        public float HighCellMetres { get; private set; } = DefaultHighCellMetres;

        public float UltraCellMetres { get; private set; } = DefaultUltraCellMetres;

        /// <summary>How strongly waves bend the reflection; 1 is what their real steepness gives.</summary>
        public float SlopeStrength { get; private set; } = DefaultSlopeStrength;

        /// <summary>How long foam lasts.</summary>
        public float FoamSeconds { get; private set; } = DefaultFoamSeconds;

        /// <summary>How long a hole in the duckweed takes to close again.</summary>
        public float DuckweedClosesSeconds { get; private set; } = DefaultDuckweedClosesSeconds;

        public FloatSettings Boats { get; private set; } = new FloatSettings(DefaultBoatDraughtMetres, DefaultBoatRockingSeconds, DefaultBoatRockingDamping);

        public FloatSettings Bottles { get; } = new FloatSettings(BottleDraughtMetres, BottleRockingSeconds, BottleRockingDamping);

        /// <summary>Height of the waves the wind keeps up, from trough to crest; 0 leaves undisturbed water flat.</summary>
        public float WindWaveHeightMetres { get; private set; } = DefaultWindWaveHeightMetres;

        /// <summary>From crest to crest, for most of the wind's waves.</summary>
        public float WindWaveLengthMetres { get; private set; } = DefaultWindWaveLengthMetres;

        /// <summary>How long a bottle floats before it fills and sinks.</summary>
        public float BottleFloatsSeconds { get; private set; } = DefaultBottleFloatsSeconds;

        public SplashSettings SplashOf(SplashKind kind)
        {
            if (!_splashes.TryGetValue(kind, out SplashSettings splash))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown splash.");
            }

            return splash;
        }

        public float CellMetresFor(WaterQuality quality)
        {
            switch (quality)
            {
                case WaterQuality.High:
                    return HighCellMetres;
                case WaterQuality.Ultra:
                    return UltraCellMetres;
                default:
                    throw new ArgumentOutOfRangeException(nameof(quality), quality, "Only simulated water has cells.");
            }
        }

        public WaterWavesSettings WithWaves(float depthMetres, float dampingPerSecond, float rippleDampingSquareMetresPerSecond)
        {
            DepthMetres = Positive(depthMetres, nameof(depthMetres));
            DampingPerSecond = Positive(dampingPerSecond, nameof(dampingPerSecond));
            RippleDampingSquareMetresPerSecond = ZeroOrMore(rippleDampingSquareMetresPerSecond, nameof(rippleDampingSquareMetresPerSecond));
            return this;
        }

        public WaterWavesSettings WithDetail(float windowMetres, float highCellMetres, float ultraCellMetres)
        {
            WindowMetres = Positive(windowMetres, nameof(windowMetres));
            HighCellMetres = Between(highCellMetres, (MinCellMetres, MaxCellMetres), nameof(highCellMetres));
            UltraCellMetres = Between(ultraCellMetres, (MinCellMetres, MaxCellMetres), nameof(ultraCellMetres));
            return this;
        }

        public WaterWavesSettings WithSurface(float slopeStrength, float foamSeconds, float duckweedClosesSeconds)
        {
            SlopeStrength = ZeroOrMore(slopeStrength, nameof(slopeStrength));
            FoamSeconds = Positive(foamSeconds, nameof(foamSeconds));
            DuckweedClosesSeconds = Positive(duckweedClosesSeconds, nameof(duckweedClosesSeconds));
            return this;
        }

        public WaterWavesSettings WithWind(float waveHeightMetres, float waveLengthMetres)
        {
            WindWaveHeightMetres = ZeroOrMore(waveHeightMetres, nameof(waveHeightMetres));
            WindWaveLengthMetres = Positive(waveLengthMetres, nameof(waveLengthMetres));
            return this;
        }

        public WaterWavesSettings WithFloating(FloatSettings boats, float bottleFloatsSeconds)
        {
            Boats = boats ?? throw new ArgumentNullException(nameof(boats));
            BottleFloatsSeconds = ZeroOrMore(bottleFloatsSeconds, nameof(bottleFloatsSeconds));
            return this;
        }

        public WaterWavesSettings WithSplash(SplashKind kind, SplashSettings splash)
        {
            _splashes[kind] = splash ?? throw new ArgumentNullException(nameof(splash));
            return this;
        }

        private static float Positive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
        }

        private static float ZeroOrMore(float value, string name)
        {
            return value >= 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be zero or a positive number.");
        }

        private static float Between(float value, (float Min, float Max) limits, string name)
        {
            return value >= limits.Min && value <= limits.Max ? value : throw new ArgumentOutOfRangeException(name, value, $"Must be between {limits.Min} and {limits.Max}.");
        }
    }
}
