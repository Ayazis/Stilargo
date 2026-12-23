using Stilargo.Core.Interiors.Dressing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>A shadowless rectangle of light the size of a window, facing its object's forward.</summary>
    internal static class SoftLight
    {
        public static Light AddTo(GameObject holder, Vector2 sizeMetres, WindowGlow glow)
        {
            HDAdditionalLightData data = holder.AddHDLight(LightType.Rectangle);
            var light = holder.GetComponent<Light>();
            light.areaSize = sizeMetres;
            light.lightUnit = LightUnit.Nits;

            // Unity stores the intensity of an area light in nits, so no conversion is needed.
            light.intensity = glow.LuminanceNits;
            light.range = glow.RangeMetres;
            light.useColorTemperature = true;
            light.colorTemperature = glow.TemperatureKelvin;
            light.color = Color.white;
            data.EnableShadows(false);
            return light;
        }
    }
}
