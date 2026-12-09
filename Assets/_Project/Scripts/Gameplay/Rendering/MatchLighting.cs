using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Lights the match with one <see cref="LightingPreset"/>: turns and colours the scene's sun and fill light and
    /// sets screen-space GI, exposure, fog (light shafts) and clouds through a global volume of its own that outranks the scene's.
    /// </summary>
    public sealed class MatchLighting : MonoBehaviour
    {
        // Below the view-fitted shadows' volume; neither overrides what the other sets.
        private const float OverridePriority = 900f;
        private const float HalfTurnDegrees = 180f;
        private const float FillUpwardTiltDegrees = 15f;

        private VolumeProfile _profile;

        public LightingPreset Preset { get; private set; }

        public void Construct(LightingPreset preset, bool isScreenSpaceGlobalIlluminationEnabled, SceneLights lights)
        {
            if (Preset != null)
            {
                throw new InvalidOperationException($"{nameof(MatchLighting)} is already constructed.");
            }

            Preset = preset ?? throw new ArgumentNullException(nameof(preset));
            if (lights == null)
            {
                throw new ArgumentNullException(nameof(lights));
            }

            ApplySun(lights.Sun, preset.Sun);
            ApplyFill(lights.BounceFill, preset);
            CreateOverrideVolume(isScreenSpaceGlobalIlluminationEnabled, preset.ExposureCompensationEv);
        }

        private void OnDestroy()
        {
            if (_profile != null)
            {
                Destroy(_profile);
            }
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

        private void CreateOverrideVolume(bool isScreenSpaceGlobalIlluminationEnabled, float exposureCompensationEv)
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.Add<GlobalIllumination>().enable.Override(isScreenSpaceGlobalIlluminationEnabled);
            _profile.Add<Exposure>().compensation.Override(exposureCompensationEv);
            UnityEngine.Rendering.HighDefinition.Fog fog = _profile.Add<UnityEngine.Rendering.HighDefinition.Fog>();
            fog.meanFreePath.Override(Preset.Atmosphere.FogMeanFreePathMetres);
            fog.enableVolumetricFog.Override(Preset.Atmosphere.IsVolumetricFogEnabled);
            _profile.Add<VolumetricClouds>().enable.Override(Preset.Atmosphere.AreCloudsEnabled);
            var volumeObject = new GameObject("Match lighting");
            volumeObject.transform.SetParent(transform, false);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = OverridePriority;
            volume.sharedProfile = _profile;
        }
    }
}
