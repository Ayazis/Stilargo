using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Internal render resolution, loaded from <c>Graphics.json</c>. Below 100 % the frame is rendered smaller and
    /// upscaled (DLSS on NVIDIA, otherwise FSR 2 or STP), so weaker GPUs keep their frame rate.
    /// </summary>
    public sealed class RenderScaleSettings
    {
        public const float MinPercent = 50f;
        public const float MaxPercent = 100f;

        public RenderScaleSettings(float renderScalePercent)
        {
            if (!(renderScalePercent >= MinPercent) || renderScalePercent > MaxPercent)
            {
                throw new ArgumentOutOfRangeException(nameof(renderScalePercent), renderScalePercent, $"Must be between {MinPercent} and {MaxPercent}.");
            }

            RenderScalePercent = renderScalePercent;
        }

        public static RenderScaleSettings Native { get; } = new RenderScaleSettings(MaxPercent);

        public float RenderScalePercent { get; }

        public bool IsUpscaled => RenderScalePercent < MaxPercent;
    }
}
