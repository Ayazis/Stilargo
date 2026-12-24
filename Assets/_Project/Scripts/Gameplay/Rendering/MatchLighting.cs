using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Lights the match with the current look of <see cref="LightingOptions"/>, at start and whenever the lighting menu
    /// changes it: turns and colours the scene's sun and fill light and sets screen-space GI, exposure, fog (light
    /// shafts), clouds and the colour grade through a global volume of its own that outranks the scene's.
    /// </summary>
    public sealed class MatchLighting : MonoBehaviour
    {
        // Below the view-fitted shadows' volume; neither overrides what the other sets.
        private const float OverridePriority = 900f;
        private const float HalfTurnDegrees = 180f;
        private const float FillUpwardTiltDegrees = 15f;

        private LightingOptions _options;
        private SceneLights _lights;
        private VolumeProfile _profile;
        private Exposure _exposure;
        private UnityEngine.Rendering.HighDefinition.Fog _fog;
        private VolumetricClouds _clouds;
        private ColorAdjustments _colors;
        private WhiteBalance _whiteBalance;
        private SplitToning _splitToning;
        private OvercastSkyVolume _overcastSky;
        private EveningVolume _evening;

        public void Construct(LightingOptions options, bool isScreenSpaceGlobalIlluminationEnabled, SceneLights lights)
        {
            if (_options != null)
            {
                throw new InvalidOperationException($"{nameof(MatchLighting)} is already constructed.");
            }

            _options = options ?? throw new ArgumentNullException(nameof(options));
            _lights = lights ?? throw new ArgumentNullException(nameof(lights));
            CreateOverrideVolume(isScreenSpaceGlobalIlluminationEnabled);
            _overcastSky = new OvercastSkyVolume(_profile, _lights.OvercastSky);
            _evening = new EveningVolume(transform, _lights.DuskSky);
            Subscribe();
            Apply();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            if (_options != null)
            {
                _options.Changed -= Apply;
            }
        }

        private void OnDestroy()
        {
            if (_profile != null)
            {
                Destroy(_profile);
                _evening.Dispose();
            }
        }

        // Construct runs after OnEnable when the component is added at runtime, so both subscribe; the removal first
        // keeps it to one subscription.
        private void Subscribe()
        {
            if (_options == null)
            {
                return;
            }

            _options.Changed -= Apply;
            _options.Changed += Apply;
        }

        private void Apply()
        {
            LightingPreset look = _options.Current;
            ApplySun(_lights.Sun, look.Sun);
            ApplyFill(_lights.BounceFill, look);
            _exposure.compensation.Override(look.ExposureCompensationEv);
            _fog.meanFreePath.Override(look.Atmosphere.FogMeanFreePathMetres);
            _fog.enableVolumetricFog.Override(look.Atmosphere.IsVolumetricFogEnabled);
            _clouds.enable.Override(look.Atmosphere.AreCloudsEnabled);
            _overcastSky.Apply(look.Atmosphere.OvercastSkyLux);
            _colors.saturation.Override(look.Grade.SaturationPercent);
            _colors.contrast.Override(look.Grade.ContrastPercent);
            _whiteBalance.temperature.Override(look.Grade.WarmthPercent);
            GoldenTint.Apply(_splitToning, look.Grade.GoldenTintPercent / ColorGrade.MaxPercent);
            _evening.Apply(look.Evening);
        }

        private static void ApplySun(Light sun, SunLight settings)
        {
            sun.transform.rotation = Quaternion.Euler(settings.PitchDegrees, settings.YawDegrees, 0f);
            SetPhysical(sun, settings.TemperatureKelvin, settings.IlluminanceLux);
            HDAdditionalLightData data = sun.GetComponent<HDAdditionalLightData>();
            data.softnessScale = settings.ShadowSoftness;
            // Contact shadows are per light and off by default; without this the volume's contact shadows do nothing.
            data.useContactShadow.useOverride = true;
            data.useContactShadow.@override = true;
        }

        // The fill shines up from the side facing away from the sun, like light bounced off the sunlit street.
        private static void ApplyFill(Light fill, LightingPreset preset)
        {
            fill.enabled = preset.Fill.IsOn;
            if (!preset.Fill.IsOn)
            {
                return;
            }

            SetPhysical(fill, preset.Fill.TemperatureKelvin, preset.Fill.IlluminanceLux);
            fill.transform.rotation = Quaternion.Euler(-FillUpwardTiltDegrees, preset.Sun.YawDegrees + HalfTurnDegrees, 0f);
        }

        private static void SetPhysical(Light light, float temperatureKelvin, float illuminanceLux)
        {
            light.useColorTemperature = true;
            light.colorTemperature = temperatureKelvin;
            light.lightUnit = LightUnit.Lux;
            light.intensity = illuminanceLux;
        }

        private void CreateOverrideVolume(bool isScreenSpaceGlobalIlluminationEnabled)
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.Add<GlobalIllumination>().enable.Override(isScreenSpaceGlobalIlluminationEnabled);
            _exposure = _profile.Add<Exposure>();
            _fog = _profile.Add<UnityEngine.Rendering.HighDefinition.Fog>();
            _clouds = _profile.Add<VolumetricClouds>();
            _colors = _profile.Add<ColorAdjustments>();
            _whiteBalance = _profile.Add<WhiteBalance>();
            _splitToning = _profile.Add<SplitToning>();
            var volumeObject = new GameObject("Match lighting");
            volumeObject.transform.SetParent(transform, false);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = OverridePriority;
            volume.sharedProfile = _profile;
        }
    }
}
