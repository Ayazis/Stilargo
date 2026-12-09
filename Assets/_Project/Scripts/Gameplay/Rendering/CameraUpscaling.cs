using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Points the camera at the chosen upscaler and render scale. HDRP tries DLSS first, then FSR 2 (the pipeline
    /// asset's order, set by <c>PhotorealRenderingSetup</c>); the camera only allows the ones chosen. Our render scale
    /// drives both, instead of their own "optimal" scale.
    /// </summary>
    public sealed class CameraUpscaling
    {
        private readonly HDAdditionalCameraData _camera;
        private float _renderScalePercent = UpscalingChoice.MaxPercent;

        public CameraUpscaling(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            _camera = camera.GetComponent<HDAdditionalCameraData>();
            if (_camera == null)
            {
                throw new InvalidOperationException($"Camera '{camera.name}' has no HDAdditionalCameraData. Run Stilargo → Recreate Main Scene.");
            }

            DynamicResolutionHandler.SetDynamicResScaler(() => _renderScalePercent, DynamicResScalePolicyType.ReturnsPercentage);
        }

        public void Apply(UpscalingChoice upscaling)
        {
            if (upscaling == null)
            {
                throw new ArgumentNullException(nameof(upscaling));
            }

            bool isUpscaled = upscaling.Upscaler != Upscaler.Off;
            _renderScalePercent = upscaling.EffectiveRenderScalePercent;
            _camera.allowDynamicResolution = isUpscaled;
            _camera.allowDeepLearningSuperSampling = upscaling.Upscaler == Upscaler.Dlss;
            _camera.allowFidelityFX2SuperResolution = isUpscaled;
            _camera.deepLearningSuperSamplingUseCustomAttributes = true;
            _camera.deepLearningSuperSamplingUseOptimalSettings = false;
            _camera.fidelityFX2SuperResolutionUseCustomQualitySettings = true;
            _camera.fidelityFX2SuperResolutionUseOptimalSettings = false;
        }
    }
}
