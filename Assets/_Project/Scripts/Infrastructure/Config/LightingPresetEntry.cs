using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>Lighting.json</c> → <c>presets</c>.</summary>
    [Serializable]
    public sealed class LightingPresetEntry
    {
        private const float DefaultSunPitchDegrees = 25f;
        private const float DefaultSunYawDegrees = 60f;
        private const float DefaultSunTemperatureKelvin = 4500f;
        private const float DefaultSunIlluminanceLux = 100000f;
        private const float DefaultSunShadowSoftness = 2f;
        private const float DefaultFillTemperatureKelvin = 3400f;
        private const float DefaultExposureCompensationEv = 0.2f;

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string name = string.Empty;
        [SerializeField] private float sunPitchDegrees = DefaultSunPitchDegrees;
        [SerializeField] private float sunYawDegrees = DefaultSunYawDegrees;
        [SerializeField] private float sunTemperatureKelvin = DefaultSunTemperatureKelvin;
        [SerializeField] private float sunIlluminanceLux = DefaultSunIlluminanceLux;
        [SerializeField] private float sunShadowSoftness = DefaultSunShadowSoftness;
        [SerializeField] private float fillIlluminanceLux;
        [SerializeField] private float fillTemperatureKelvin = DefaultFillTemperatureKelvin;
        [SerializeField] private float exposureCompensationEv = DefaultExposureCompensationEv;
        [SerializeField] private float fogMeanFreePathMetres = SkyAtmosphere.DefaultFogMeanFreePathMetres;
        [SerializeField] private bool isVolumetricFogEnabled;
        [SerializeField] private bool areCloudsEnabled;
        [SerializeField] private bool isLeftOutOfRandom;

        public LightingPreset ToPreset()
        {
            var sun = new SunLight(sunPitchDegrees, sunYawDegrees, sunTemperatureKelvin, sunIlluminanceLux).WithShadowSoftness(sunShadowSoftness);
            LightingPreset preset = new LightingPreset(name, sun, new FillLight(fillIlluminanceLux, fillTemperatureKelvin), exposureCompensationEv)
                .WithAtmosphere(AtmosphereOf());
            return isLeftOutOfRandom ? preset.LeftOutOfRandom() : preset;
        }

        private SkyAtmosphere AtmosphereOf()
        {
            var atmosphere = new SkyAtmosphere(fogMeanFreePathMetres);
            if (isVolumetricFogEnabled)
            {
                atmosphere.WithVolumetricFog();
            }

            if (areCloudsEnabled)
            {
                atmosphere.WithClouds();
            }

            return atmosphere;
        }
    }
}
