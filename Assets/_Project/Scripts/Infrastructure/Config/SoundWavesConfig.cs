using System;
using Stilargo.Core.Sound;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>SoundWaves.json</c>. Defaults match a new <see cref="SoundTravelSettings"/>.</summary>
    [Serializable]
    public sealed class SoundWavesConfig
    {
        public const string FileName = "SoundWaves.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float cornerKeptFraction = SoundTravelSettings.DefaultCornerKeptFraction;
        [SerializeField] private float shutDoorKeptFraction = SoundTravelSettings.DefaultShutDoorKeptFraction;
        [SerializeField] private float waveSpeedMetresPerSecond = SoundTravelSettings.DefaultWaveSpeedMetresPerSecond;
        [SerializeField] private float waveOpacity = SoundTravelSettings.DefaultWaveOpacity;
        [SerializeField] private float loudNoiseMetres = SoundTravelSettings.DefaultLoudNoiseMetres;
        [SerializeField] private float proneStrideMetres = SoundTravelSettings.DefaultProneStrideMetres;
        [SerializeField] private float wavesPerSecond = SoundTravelSettings.DefaultWavesPerSecond;
        [SerializeField] private float longestWaveTravelSeconds = SoundTravelSettings.DefaultLongestWaveTravelSeconds;
        [SerializeField] private float echoKeptFraction = SoundTravelSettings.DefaultEchoKeptFraction;
        [SerializeField] private float blockedVolumeFraction = SoundTravelSettings.DefaultBlockedVolumeFraction;
        [SerializeField] private float blockedCutoffHertz = SoundTravelSettings.DefaultBlockedCutoffHertz;
        [SerializeField] private float tracingMillisecondsPerFrame = SoundTravelSettings.DefaultTracingMillisecondsPerFrame;

        public static SoundTravelSettings Load()
        {
            return ConfigFile.Read<SoundWavesConfig>(FileName).ToSettings();
        }

        public SoundTravelSettings ToSettings()
        {
            try
            {
                return new SoundTravelSettings()
                    .WithLosses(cornerKeptFraction, shutDoorKeptFraction)
                    .WithWave(waveSpeedMetresPerSecond, waveOpacity, loudNoiseMetres)
                    .WithRhythm(wavesPerSecond, longestWaveTravelSeconds)
                    .WithEchoes(echoKeptFraction)
                    .WithBlockedHearing(blockedVolumeFraction, blockedCutoffHertz)
                    .WithProneStride(proneStrideMetres)
                    .WithTracing(tracingMillisecondsPerFrame);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
