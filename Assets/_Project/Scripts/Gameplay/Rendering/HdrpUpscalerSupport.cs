using Stilargo.Core.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Asks HDRP which upscalers it detected on this graphics card (known once the pipeline has rendered).</summary>
    public sealed class HdrpUpscalerSupport : IUpscalerSupport
    {
        public bool IsSupported(Upscaler upscaler)
        {
            switch (upscaler)
            {
                case Upscaler.Dlss:
                    return HDDynamicResolutionPlatformCapabilities.DLSSDetected;
                case Upscaler.Fsr2:
                    return HDDynamicResolutionPlatformCapabilities.FSR2Detected;
                default:
                    return true;
            }
        }
    }
}
