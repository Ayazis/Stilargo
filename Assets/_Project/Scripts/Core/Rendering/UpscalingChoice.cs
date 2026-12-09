using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>The upscaler and the share of the screen the camera renders before it upscales.</summary>
    public sealed class UpscalingChoice
    {
        public const float MinPercent = 50f;
        public const float MaxPercent = 100f;

        public UpscalingChoice(Upscaler upscaler, float renderScalePercent)
        {
            if (!(renderScalePercent >= MinPercent) || renderScalePercent > MaxPercent)
            {
                throw new ArgumentOutOfRangeException(nameof(renderScalePercent), renderScalePercent, $"Must be between {MinPercent} and {MaxPercent}.");
            }

            Upscaler = upscaler;
            RenderScalePercent = renderScalePercent;
        }

        public Upscaler Upscaler { get; }

        /// <summary>The chosen render scale; see <see cref="EffectiveRenderScalePercent"/> for what is rendered.</summary>
        public float RenderScalePercent { get; }

        /// <summary>Without an upscaler the frame is always rendered at full size.</summary>
        public float EffectiveRenderScalePercent => Upscaler == Upscaler.Off ? MaxPercent : RenderScalePercent;

        public UpscalingChoice WithUpscaler(Upscaler upscaler)
        {
            return new UpscalingChoice(upscaler, RenderScalePercent);
        }

        public UpscalingChoice WithRenderScale(float renderScalePercent)
        {
            return new UpscalingChoice(Upscaler, renderScalePercent);
        }
    }
}
