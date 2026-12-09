using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Shared per-scene rendering defaults for the scene builders, so every generated scene gets the same
    /// TAA camera, physical sun and global sky/exposure/post volume.
    /// </summary>
    public static class PhotorealSceneDefaults
    {
        public const string VolumeProfilePath = "Assets/_Project/Settings/PhotorealVolumeProfile.asset";

        // Golden-hour sun at roughly 100,000 lux. The physically based sky reddens it further through the long
        // low-angle path, so the light itself starts only warm, not orange.
        private const float SunTemperatureKelvin = 4500f;
        private const float SunIlluminanceLux = 100000f;
        // Doubles the physical penumbra for the soft-edged long shadows of the concept art (haze scatters the low sun)
        // without enlarging the sun disk in the sky.
        private const float SunShadowSoftnessScale = 2f;
        // HDRP caps the PCSS blur at 0.56 m; the church tower's long shadow needs room for its wider penumbra.
        private const float SunMaxPenumbraMeters = 1f;

        // Warm bounce: nothing can be baked and SSGI cannot see the sunlit facades that face away from the RTS
        // camera, so a weak shadowless light stands in for sunlight bounced off sunlit streets and walls. It shines
        // slightly upward from the side opposite the sun, so it reaches the walls and eaves facing away from the sun
        // and never the ground.
        // Estimate: about 30,000 lux on sunlit ground x 0.3 albedo, half of it reaching a wall, minus shaded street.
        private const float BounceFillTemperatureKelvin = 3400f;
        private const float BounceFillIlluminanceLux = 2000f;
        private const float BounceFillUpwardTiltDegrees = 15f;
        private const float HalfTurnDegrees = 180f;

        // Above HDRP's default of 0.5: crisper TAA at the cost of slight edge ringing.
        private const float TaaSharpenStrength = 0.8f;
        private const string VolumeName = "Global Volume";

        public static void ConfigureCamera(Camera camera)
        {
            // HDRP may already have added its camera data when the Camera component was created.
            HDAdditionalCameraData data = camera.GetComponent<HDAdditionalCameraData>();
            if (data == null)
            {
                data = camera.gameObject.AddComponent<HDAdditionalCameraData>();
            }

            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            data.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            data.taaSharpenStrength = TaaSharpenStrength;
        }

        public static Light CreateSun(string name)
        {
            var sunObject = new GameObject(name);
            HDAdditionalLightData data = sunObject.AddHDLight(LightType.Directional);
            data.softnessScale = SunShadowSoftnessScale;
            data.dirLightPCSSMaxPenumbraSize = SunMaxPenumbraMeters;
            // Contact shadows are per light and off by default; the volume's contact shadows need the sun to opt in.
            data.useContactShadow.useOverride = true;
            data.useContactShadow.@override = true;
            Light sun = sunObject.GetComponent<Light>();
            ConfigurePhysicalLight(sun, SunTemperatureKelvin, SunIlluminanceLux);
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            return sun;
        }

        /// <summary>
        /// The warm bounce light for <paramref name="sun"/>: create it after the sun is turned to its final direction.
        /// </summary>
        public static Light CreateBounceFill(string name, Light sun)
        {
            var fillObject = new GameObject(name);
            HDAdditionalLightData data = fillObject.AddHDLight(LightType.Directional);
            // Not a second sun: no disk or scattering in the sky, no highlights, no haze glow.
            data.interactsWithSky = false;
            data.affectSpecular = false;
            data.volumetricDimmer = 0f;
            Light fill = fillObject.GetComponent<Light>();
            ConfigurePhysicalLight(fill, BounceFillTemperatureKelvin, BounceFillIlluminanceLux);
            // Shadowless also keeps HDRP picking the real sun as the shadow-casting sun light.
            fill.shadows = LightShadows.None;
            float awayFromSunYawDegrees = sun.transform.eulerAngles.y + HalfTurnDegrees;
            fillObject.transform.rotation = Quaternion.Euler(-BounceFillUpwardTiltDegrees, awayFromSunYawDegrees, 0f);
            return fill;
        }

        private static void ConfigurePhysicalLight(Light light, float temperatureKelvin, float illuminanceLux)
        {
            light.useColorTemperature = true;
            light.colorTemperature = temperatureKelvin;
            light.color = Color.white;
            light.lightUnit = LightUnit.Lux;
            light.intensity = illuminanceLux;
        }

        public static void CreateGlobalVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                throw new InvalidOperationException($"No volume profile at {VolumeProfilePath}. Run Stilargo → Apply Photoreal Rendering Settings first.");
            }

            var volumeObject = new GameObject(VolumeName);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
    }
}
