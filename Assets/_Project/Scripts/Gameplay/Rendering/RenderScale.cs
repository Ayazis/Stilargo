using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Applies <c>Graphics.json</c>'s render scale: the camera renders at that share of the screen and the
    /// pipeline's upscaler (DLSS, then FSR 2, then STP) brings it back to full size.
    /// </summary>
    public static class RenderScale
    {
        public static void Apply(RenderScaleSettings settings, Camera camera)
        {
            if (settings == null || camera == null)
            {
                throw new ArgumentNullException(settings == null ? nameof(settings) : nameof(camera));
            }

            if (!settings.IsUpscaled)
            {
                return;
            }

            HDAdditionalCameraData data = camera.GetComponent<HDAdditionalCameraData>();
            data.allowDynamicResolution = true;
            data.allowDeepLearningSuperSampling = true;
            data.allowFidelityFX2SuperResolution = true;
            float percent = settings.RenderScalePercent;
            DynamicResolutionHandler.SetDynamicResScaler(() => percent, DynamicResScalePolicyType.ReturnsPercentage);
        }
    }
}
