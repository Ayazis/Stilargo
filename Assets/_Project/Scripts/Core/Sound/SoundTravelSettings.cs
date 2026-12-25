using System;

namespace Stilargo.Core.Sound
{
    /// <summary>Tunable values from <c>SoundWaves.json</c>: what corners and shut doors take from a sound, and how its wave looks.</summary>
    public sealed class SoundTravelSettings
    {
        public const float DefaultCornerKeptFraction = 0.6f;
        public const float DefaultShutDoorKeptFraction = 0.35f;
        public const float DefaultWaveSpeedMetresPerSecond = 8f;
        public const float DefaultWaveOpacity = 0.2f;
        public const float DefaultLoudNoiseMetres = 20f;
        public const float DefaultProneStrideMetres = 0.7f;
        public const float DefaultWavesPerSecond = 8f;
        public const float DefaultLongestWaveTravelSeconds = 1.8f;
        public const float DefaultEchoKeptFraction = 0.5f;
        public const float DefaultBlockedVolumeFraction = 0.4f;
        public const float DefaultBlockedCutoffHertz = 900f;
        public const float DefaultTracingMillisecondsPerFrame = 1.5f;

        /// <summary>The share of its remaining range a sound keeps when it bends 90 degrees round a corner.</summary>
        public float CornerKeptFraction { get; private set; } = DefaultCornerKeptFraction;

        /// <summary>The share of its remaining range a sound keeps when it goes through a shut door or a window.</summary>
        public float ShutDoorKeptFraction { get; private set; } = DefaultShutDoorKeptFraction;

        /// <summary>How fast the drawn wave spreads; much slower than real sound, so it can be followed.</summary>
        public float WaveSpeedMetresPerSecond { get; private set; } = DefaultWaveSpeedMetresPerSecond;

        public float WaveOpacity { get; private set; } = DefaultWaveOpacity;

        /// <summary>Sounds that carry this far or further get the full warning colour.</summary>
        public float LoudNoiseMetres { get; private set; } = DefaultLoudNoiseMetres;

        /// <summary>How many wave lines leave the source each second while the sound lasts.</summary>
        public float WavesPerSecond { get; private set; } = DefaultWavesPerSecond;

        /// <summary>Waves of far-carrying sounds go faster, so none takes longer than this to run out.</summary>
        public float LongestWaveTravelSeconds { get; private set; } = DefaultLongestWaveTravelSeconds;

        /// <summary>The share of its remaining range the drawn echo off a wall keeps; zero draws no echoes.</summary>
        public float EchoKeptFraction { get; private set; } = DefaultEchoKeptFraction;

        /// <summary>How loud the player still hears a sound that no open way leads to.</summary>
        public float BlockedVolumeFraction { get; private set; } = DefaultBlockedVolumeFraction;

        /// <summary>Everything above this pitch is lost from a sound that no open way leads to.</summary>
        public float BlockedCutoffHertz { get; private set; } = DefaultBlockedCutoffHertz;

        /// <summary>How long working out the ways to the player's ears may take out of one frame.</summary>
        public float TracingMillisecondsPerFrame { get; private set; } = DefaultTracingMillisecondsPerFrame;

        public SoundTravelSettings WithTracing(float millisecondsPerFrame)
        {
            RequirePositive(millisecondsPerFrame, nameof(millisecondsPerFrame));
            TracingMillisecondsPerFrame = millisecondsPerFrame;
            return this;
        }

        /// <summary>How fast the waves of a sound that carries this far are drawn.</summary>
        public float WaveSpeedFor(float radiusMetres)
        {
            return Math.Max(WaveSpeedMetresPerSecond, radiusMetres / LongestWaveTravelSeconds);
        }

        public SoundTravelSettings WithRhythm(float wavesPerSecond, float longestTravelSeconds)
        {
            RequirePositive(wavesPerSecond, nameof(wavesPerSecond));
            RequirePositive(longestTravelSeconds, nameof(longestTravelSeconds));
            WavesPerSecond = wavesPerSecond;
            LongestWaveTravelSeconds = longestTravelSeconds;
            return this;
        }

        public SoundTravelSettings WithEchoes(float keptFraction)
        {
            RequireFraction(keptFraction, nameof(keptFraction));
            EchoKeptFraction = keptFraction;
            return this;
        }

        public SoundTravelSettings WithBlockedHearing(float volumeFraction, float cutoffHertz)
        {
            RequireFraction(volumeFraction, nameof(volumeFraction));
            RequirePositive(cutoffHertz, nameof(cutoffHertz));
            BlockedVolumeFraction = volumeFraction;
            BlockedCutoffHertz = cutoffHertz;
            return this;
        }

        /// <summary>Crawling makes a sound each time this much ground is covered.</summary>
        public float ProneStrideMetres { get; private set; } = DefaultProneStrideMetres;

        public SoundTravelSettings WithProneStride(float metres)
        {
            RequirePositive(metres, nameof(metres));
            ProneStrideMetres = metres;
            return this;
        }

        public SoundTravelSettings WithLosses(float cornerKeptFraction, float shutDoorKeptFraction)
        {
            RequireFraction(cornerKeptFraction, nameof(cornerKeptFraction));
            RequireFraction(shutDoorKeptFraction, nameof(shutDoorKeptFraction));
            CornerKeptFraction = cornerKeptFraction;
            ShutDoorKeptFraction = shutDoorKeptFraction;
            return this;
        }

        public SoundTravelSettings WithWave(float speedMetresPerSecond, float opacity, float loudNoiseMetres)
        {
            RequirePositive(speedMetresPerSecond, nameof(speedMetresPerSecond));
            RequireFraction(opacity, nameof(opacity));
            RequirePositive(loudNoiseMetres, nameof(loudNoiseMetres));
            WaveSpeedMetresPerSecond = speedMetresPerSecond;
            WaveOpacity = opacity;
            LoudNoiseMetres = loudNoiseMetres;
            return this;
        }

        private static void RequireFraction(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be between 0 and 1.");
            }
        }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }
        }
    }
}
