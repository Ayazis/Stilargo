using System;
using System.Linq;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Lighting.json</c>; see <see cref="MatchLightingSettings"/>.</summary>
    [Serializable]
    public sealed class LightingConfig
    {
        public const string FileName = "Lighting.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string presetName = MatchLightingSettings.RandomPresetName;
        [SerializeField] private bool isScreenSpaceGlobalIlluminationEnabled = true;
        [SerializeField] private bool areBlockReflectionProbesEnabled = true;
        [SerializeField] private float probeHeightMetres = MatchLightingSettings.DefaultProbeHeightMetres;
        [SerializeField] private float probeBlendDistanceMetres = MatchLightingSettings.DefaultProbeBlendDistanceMetres;
        [SerializeField] private TimeOfDayEntry timeOfDay = new TimeOfDayEntry();
        [SerializeField] private LightingPresetEntry[] presets = Array.Empty<LightingPresetEntry>();

        public static MatchLightingSettings Load()
        {
            return ConfigFile.Read<LightingConfig>(FileName).ToSettings();
        }

        public MatchLightingSettings ToSettings()
        {
            try
            {
                return new MatchLightingSettings(presets.Select(preset => preset.ToPreset()), presetName)
                    .WithBounceLight(isScreenSpaceGlobalIlluminationEnabled, areBlockReflectionProbesEnabled)
                    .WithProbes(probeHeightMetres, probeBlendDistanceMetres)
                    .WithTimeOfDay(timeOfDay.ToSettings());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
