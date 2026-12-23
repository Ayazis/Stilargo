using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// How a match is lit, loaded from <c>Lighting.json</c>: the mood presets, which one to use (or a random one per
    /// match), and the bounce light (screen-space GI and a reflection probe over every block).
    /// </summary>
    public sealed class MatchLightingSettings
    {
        /// <summary>The preset name that asks for a random preset each match.</summary>
        public const string RandomPresetName = "random";

        private const string GoldenHourName = "goldenHour";
        private const float GoldenHourSunPitchDegrees = 25f;
        private const float GoldenHourSunYawDegrees = 60f;
        private const float GoldenHourSunTemperatureKelvin = 4500f;
        private const float GoldenHourSunIlluminanceLux = 100000f;
        private const float GoldenHourExposureCompensationEv = 0.2f;

        public const float DefaultProbeHeightMetres = 12f;
        public const float DefaultProbeBlendDistanceMetres = 4f;

        private readonly List<LightingPreset> _presets;

        public MatchLightingSettings(IEnumerable<LightingPreset> presets, string presetName)
        {
            if (presets == null)
            {
                throw new ArgumentNullException(nameof(presets));
            }

            _presets = presets.ToList();
            if (_presets.Count == 0)
            {
                throw new ArgumentException("At least one lighting preset is needed.", nameof(presets));
            }

            RequireUniqueNames();
            if (presetName != RandomPresetName && FindPreset(presetName) == null)
            {
                throw new ArgumentException($"There is no lighting preset named '{presetName}'.", nameof(presetName));
            }

            if (presetName == RandomPresetName && !_presets.Any(preset => preset.IsPickedAtRandom))
            {
                throw new ArgumentException("A random match needs a preset that may be picked at random.", nameof(presets));
            }

            PresetName = presetName;
        }

        /// <summary>The golden-hour look the scene is built with; used until <c>Lighting.json</c> is loaded.</summary>
        public static MatchLightingSettings Default => new MatchLightingSettings(new[] { GoldenHour() }, GoldenHourName);

        public IReadOnlyList<LightingPreset> Presets => _presets;

        public string PresetName { get; }

        public bool IsRandom => PresetName == RandomPresetName;

        public bool IsScreenSpaceGlobalIlluminationEnabled { get; private set; } = true;

        public bool AreBlockReflectionProbesEnabled { get; private set; } = true;

        /// <summary>Height of each block's probe capture point above the street, about the middle of the facades.</summary>
        public float ProbeHeightMetres { get; private set; } = DefaultProbeHeightMetres;

        /// <summary>How far past its block a probe fades into its neighbours.</summary>
        public float ProbeBlendDistanceMetres { get; private set; } = DefaultProbeBlendDistanceMetres;

        /// <summary>How the lighting menu's time of day moves the light.</summary>
        public TimeOfDaySettings TimeOfDay { get; private set; } = TimeOfDaySettings.Default;

        public MatchLightingSettings WithTimeOfDay(TimeOfDaySettings timeOfDay)
        {
            TimeOfDay = timeOfDay ?? throw new ArgumentNullException(nameof(timeOfDay));
            return this;
        }

        public MatchLightingSettings WithBounceLight(bool isScreenSpaceGlobalIlluminationEnabled, bool areBlockReflectionProbesEnabled)
        {
            IsScreenSpaceGlobalIlluminationEnabled = isScreenSpaceGlobalIlluminationEnabled;
            AreBlockReflectionProbesEnabled = areBlockReflectionProbesEnabled;
            return this;
        }

        public MatchLightingSettings WithProbes(float heightMetres, float blendDistanceMetres)
        {
            LightingPreset.RequireNonNegative(blendDistanceMetres, nameof(blendDistanceMetres));
            if (!(heightMetres > 0f) || float.IsInfinity(heightMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(heightMetres), heightMetres, "Must be a positive number.");
            }

            ProbeHeightMetres = heightMetres;
            ProbeBlendDistanceMetres = blendDistanceMetres;
            return this;
        }

        /// <summary>The named preset, or one drawn from <paramref name="random"/> when the name is <see cref="RandomPresetName"/>.</summary>
        public LightingPreset PresetFor(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            return IsRandom ? RandomPreset(random) : FindPreset(PresetName);
        }

        /// <summary>The same settings always using the named preset; throws when no preset has that name.</summary>
        public MatchLightingSettings Pinned(string presetName)
        {
            return new MatchLightingSettings(_presets, presetName)
                .WithBounceLight(IsScreenSpaceGlobalIlluminationEnabled, AreBlockReflectionProbesEnabled)
                .WithProbes(ProbeHeightMetres, ProbeBlendDistanceMetres)
                .WithTimeOfDay(TimeOfDay);
        }

        private static LightingPreset GoldenHour()
        {
            var sun = new SunLight(GoldenHourSunPitchDegrees, GoldenHourSunYawDegrees, GoldenHourSunTemperatureKelvin, GoldenHourSunIlluminanceLux);
            return new LightingPreset(GoldenHourName, sun, FillLight.Off, GoldenHourExposureCompensationEv);
        }

        private LightingPreset RandomPreset(Random random)
        {
            List<LightingPreset> candidates = _presets.Where(preset => preset.IsPickedAtRandom).ToList();
            return candidates[random.Next(candidates.Count)];
        }

        private LightingPreset FindPreset(string name)
        {
            return _presets.FirstOrDefault(preset => preset.Name == name);
        }

        private void RequireUniqueNames()
        {
            string duplicate = _presets.GroupBy(preset => preset.Name).Where(group => group.Count() > 1).Select(group => group.Key).FirstOrDefault();
            if (duplicate != null)
            {
                throw new ArgumentException($"Two lighting presets are named '{duplicate}'.");
            }

            if (FindPreset(RandomPresetName) != null)
            {
                throw new ArgumentException($"'{RandomPresetName}' is reserved; give the preset another name.");
            }
        }
    }
}
