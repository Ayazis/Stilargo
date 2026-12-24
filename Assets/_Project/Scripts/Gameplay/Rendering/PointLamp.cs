using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>A lamp as an HDRP point light, set from a <see cref="LampLight"/>.</summary>
    internal static class PointLamp
    {
        private const float GlassRadiusMetres = 0.06f;

        // The lantern's own frame around the bulb would throw the whole street into shadow.
        private const float ShadowStartMetres = 0.45f;

        public static Light Create(string name, Transform parent, Vector3 position)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.position = position;
            HDAdditionalLightData data = holder.AddHDLight(LightType.Point);
            data.shapeRadius = GlassRadiusMetres;
            Light lamp = holder.GetComponent<Light>();
            lamp.useColorTemperature = true;
            lamp.color = Color.white;
            lamp.lightUnit = LightUnit.Candela;
            lamp.enabled = false;
            return lamp;
        }

        public static void CastShadows(Light lamp, int facePixels, ShadowUpdateMode update)
        {
            HDAdditionalLightData data = lamp.GetComponent<HDAdditionalLightData>();
            data.SetShadowResolutionOverride(true);
            data.SetShadowResolution(facePixels);
            data.shadowNearPlane = ShadowStartMetres;
            data.shadowUpdateMode = update;
            data.EnableShadows(true);
        }

        public static void Set(Light lamp, LampLight light)
        {
            lamp.enabled = light.IsOn;
            lamp.intensity = light.Candela;
            lamp.range = light.RangeMetres;
            lamp.colorTemperature = light.TemperatureKelvin;
        }
    }
}
