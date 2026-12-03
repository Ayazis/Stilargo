using System;
using Stilargo.Core.Sound;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Sound.json</c>. Defaults match a new <see cref="NoiseSettings"/>.</summary>
    [Serializable]
    public sealed class SoundConfig
    {
        public const string FileName = "Sound.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float hearingRadiusMetres = NoiseSettings.DefaultHearingRadiusMetres;
        [SerializeField] private float minErrorMetres = NoiseSettings.DefaultMinErrorMetres;
        [SerializeField] private float errorFractionOfDistance = NoiseSettings.DefaultErrorFractionOfDistance;
        [SerializeField] private float pulseSeconds = NoiseSettings.DefaultPulseSeconds;
        [SerializeField] private float mergeRadiusMetres = NoiseSettings.DefaultMergeRadiusMetres;

        public static NoiseSettings Load()
        {
            return ConfigFile.Read<SoundConfig>(FileName).ToSettings();
        }

        public NoiseSettings ToSettings()
        {
            try
            {
                return new NoiseSettings()
                    .WithHearingRadius(hearingRadiusMetres)
                    .WithMinError(minErrorMetres)
                    .WithErrorFraction(errorFractionOfDistance)
                    .WithPulseDuration(pulseSeconds)
                    .WithMergeRadius(mergeRadiusMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
