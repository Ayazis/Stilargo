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

        public UpscalingChoice Upscaling { get; private set; }

        public GraphicsEffects Effects { get; private set; }

        public ShadowQuality Shadows { get; private set; }

        public WaterQuality Water { get; private set; } = WaterQuality.High;

        /// <summary>Comes with the preset; the graphics menu has no setting of its own for it.</summary>
        public SceneDetail Scene { get; private set; } = SceneDetail.Default;

        public bool IsOn(GraphicsEffects effect)
        {
            return (Effects & effect) == effect;
        }

        public GraphicsQuality WithUpscaling(UpscalingChoice upscaling)
        {
            GraphicsQuality changed = Copy();
            changed.Upscaling = upscaling ?? throw new ArgumentNullException(nameof(upscaling));
            return changed;
        }

        public GraphicsQuality WithEffectToggled(GraphicsEffects effect)
        {
            if (effect == GraphicsEffects.None || (effect & (effect - 1)) != 0)
            {
                throw new ArgumentException("Toggle one effect at a time.", nameof(effect));
            }

            GraphicsQuality changed = Copy();
            changed.Effects ^= effect;
            return changed;
        }

        public GraphicsQuality WithShadows(ShadowQuality shadows)
        {
            GraphicsQuality changed = Copy();
            changed.Shadows = shadows;
            return changed;
        }

        public GraphicsQuality WithWater(WaterQuality water)
        {
            GraphicsQuality changed = Copy();
            changed.Water = water;
            return changed;
        }

        public GraphicsQuality WithScene(SceneDetail scene)
        {
            GraphicsQuality changed = Copy();
            changed.Scene = scene ?? throw new ArgumentNullException(nameof(scene));
            return changed;
        }

        private GraphicsQuality Copy()
        {
            return (GraphicsQuality)MemberwiseClone();
        }
    }
}
