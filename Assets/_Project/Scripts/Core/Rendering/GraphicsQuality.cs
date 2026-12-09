using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>Everything about how a frame is rendered that trades looks for frame rate.</summary>
    public sealed class GraphicsQuality
    {
        public GraphicsQuality(UpscalingChoice upscaling, GraphicsEffects effects, ShadowQuality shadows)
        {
            Upscaling = upscaling ?? throw new ArgumentNullException(nameof(upscaling));
            if ((effects & ~GraphicsEffects.All) != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(effects), effects, "Unknown graphics effect.");
            }

            Effects = effects;
            Shadows = shadows;
        }

        public UpscalingChoice Upscaling { get; }

        public GraphicsEffects Effects { get; }

        public ShadowQuality Shadows { get; }

        public bool IsOn(GraphicsEffects effect)
        {
            return (Effects & effect) == effect;
        }

        public GraphicsQuality WithUpscaling(UpscalingChoice upscaling)
        {
            return new GraphicsQuality(upscaling, Effects, Shadows);
        }

        public GraphicsQuality WithEffectToggled(GraphicsEffects effect)
        {
            if (effect == GraphicsEffects.None || (effect & (effect - 1)) != 0)
            {
                throw new ArgumentException("Toggle one effect at a time.", nameof(effect));
            }

            return new GraphicsQuality(Upscaling, Effects ^ effect, Shadows);
        }

        public GraphicsQuality WithShadows(ShadowQuality shadows)
        {
            return new GraphicsQuality(Upscaling, Effects, shadows);
        }
    }
}
