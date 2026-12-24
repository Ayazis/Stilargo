using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>A lamp as an HDRP spot light with shadows, set from a <see cref="SpotBeam"/>.</summary>
    internal static class SpotLamp
    {
        private const float GlassRadiusMetres = 0.02f;
        private const int ShadowPixels = 1024;

        public static Light Create(string name, Transform parent)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            HDAdditionalLightData data = holder.AddHDLight(LightType.Spot);
            data.shapeRadius = GlassRadiusMetres;
            data.SetShadowResolutionOverride(true);
            data.SetShadowResolution(ShadowPixels);
            data.shadowUpdateMode = ShadowUpdateMode.EveryFrame;
            data.EnableShadows(true);
            Light lamp = holder.GetComponent<Light>();
            lamp.useColorTemperature = true;
            lamp.color = Color.white;
            lamp.lightUnit = LightUnit.Candela;
            lamp.enabled = false;
            return lamp;
        }

        public static void Set(Light lamp, SpotBeam beam)
        {
            lamp.enabled = beam.Lamp.IsOn;
            lamp.intensity = beam.Lamp.Candela;
            lamp.range = beam.Lamp.RangeMetres;
            lamp.colorTemperature = beam.Lamp.TemperatureKelvin;
            lamp.spotAngle = beam.ConeDegrees;
            lamp.innerSpotAngle = beam.ConeDegrees * beam.InnerConeShare;
        }

        /// <summary>Things nearer to the lamp than this throw no shadow, such as the hand that holds it.</summary>
        public static void StartShadowsAt(Light lamp, float metres)
        {
            lamp.GetComponent<HDAdditionalLightData>().shadowNearPlane = metres;
        }
    }
}
