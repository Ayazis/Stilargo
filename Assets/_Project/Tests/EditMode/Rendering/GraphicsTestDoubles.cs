using System.Collections.Generic;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    internal sealed class FakeUpscalerSupport : IUpscalerSupport
    {
        public bool IsDlssSupported { get; set; } = true;

        public bool IsFsr2Supported { get; set; } = true;

        public bool IsSupported(Upscaler upscaler)
        {
            return upscaler == Upscaler.Dlss ? IsDlssSupported : upscaler != Upscaler.Fsr2 || IsFsr2Supported;
        }
    }

    internal sealed class FakeGraphicsChoicesStore : IGraphicsChoicesStore
    {
        public GraphicsChoices Saved { get; set; }

        public int SaveCount { get; private set; }

        public bool TryLoad(out GraphicsChoices choices)
        {
            choices = Saved;
            return Saved != null;
        }

        public void Save(GraphicsChoices choices)
        {
            Saved = choices;
            SaveCount++;
        }
    }

    internal static class GraphicsFixtures
    {
        public static readonly ScreenSize FullHd = new ScreenSize(1920, 1080);
        public static readonly ScreenSize Hd = new ScreenSize(1280, 720);

        public static GraphicsQuality Quality(Upscaler upscaler, float renderScalePercent, GraphicsEffects effects)
        {
            return new GraphicsQuality(new UpscalingChoice(upscaler, renderScalePercent), effects, ShadowQuality.High);
        }

        public static GraphicsPresets Presets()
        {
            return new GraphicsPresets(new List<GraphicsPreset>
            {
                new GraphicsPreset("Low", Quality(Upscaler.Dlss, 50f, GraphicsEffects.None)),
                new GraphicsPreset("High", Quality(Upscaler.Dlss, 67f, GraphicsEffects.All))
            }, "High");
        }

        public static DisplayChoice Display()
        {
            return new DisplayChoice(FullHd, WindowMode.Borderless, FrameRateLimit.VSync);
        }

        public static GraphicsCapabilities Capabilities(FakeUpscalerSupport upscalers)
        {
            return new GraphicsCapabilities(upscalers, new[] { FullHd, Hd }, Display());
        }
    }
}
