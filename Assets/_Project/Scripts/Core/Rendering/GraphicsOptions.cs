using System;
using System.Collections.Generic;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The player's live graphics choices. Starts from the saved choices (or the default preset and the display as
    /// found), steps each setting on request, saves every change and raises <see cref="Changed"/> so the views
    /// apply it.
    /// </summary>
    public sealed class GraphicsOptions
    {
        private static readonly IReadOnlyList<Upscaler> UpscalerOrder = new[] { Upscaler.Off, Upscaler.Fsr2, Upscaler.Dlss };
        private static readonly IReadOnlyList<ShadowQuality> ShadowOrder = new[] { ShadowQuality.Low, ShadowQuality.Medium, ShadowQuality.High };
        private static readonly IReadOnlyList<WindowMode> WindowModeOrder = new[] { WindowMode.Fullscreen, WindowMode.Borderless, WindowMode.Windowed };

        private readonly IGraphicsChoicesStore _store;

        public GraphicsOptions(GraphicsPresets presets, GraphicsCapabilities capabilities, IGraphicsChoicesStore store)
        {
            Presets = presets ?? throw new ArgumentNullException(nameof(presets));
            Capabilities = capabilities ?? throw new ArgumentNullException(nameof(capabilities));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            Choices = _store.TryLoad(out GraphicsChoices saved)
                ? FollowPreset(saved)
                : GraphicsChoices.FromPreset(Presets.Default, Capabilities.StartingDisplay);
        }

        public event Action Changed;

        public GraphicsPresets Presets { get; }

        public GraphicsCapabilities Capabilities { get; }

        public GraphicsChoices Choices { get; private set; }

        /// <summary>The upscaler that actually runs: the chosen one where this graphics card supports it.</summary>
        public Upscaler EffectiveUpscaler => Capabilities.Resolve(Choices.Quality.Upscaling.Upscaler);

        public void NextPreset()
        {
            GraphicsPreset next = Presets.After(Choices.PresetName);
            Apply(GraphicsChoices.FromPreset(next, Choices.Display));
        }

        public void NextUpscaler()
        {
            Upscaler next = EffectiveUpscaler;
            do
            {
                next = Cycling.Next(UpscalerOrder, next);
            }
            while (Capabilities.Resolve(next) != next);

            ApplyQuality(Choices.Quality.WithUpscaling(Choices.Quality.Upscaling.WithUpscaler(next)));
        }

        public void NextRenderScale()
        {
            UpscalingChoice upscaling = Choices.Quality.Upscaling;
            ApplyQuality(Choices.Quality.WithUpscaling(upscaling.WithRenderScale(RenderScaleSteps.After(upscaling.RenderScalePercent))));
        }

        public void ToggleEffect(GraphicsEffects effect)
        {
            ApplyQuality(Choices.Quality.WithEffectToggled(effect));
        }

        public void NextShadowQuality()
        {
            ApplyQuality(Choices.Quality.WithShadows(Cycling.Next(ShadowOrder, Choices.Quality.Shadows)));
        }

        public void NextScreenSize()
        {
            ApplyDisplay(Choices.Display.WithSize(Cycling.Next(Capabilities.ScreenSizes, Choices.Display.Size)));
        }

        public void NextWindowMode()
        {
            ApplyDisplay(Choices.Display.WithMode(Cycling.Next(WindowModeOrder, Choices.Display.Mode)));
        }

        public void NextFrameRateLimit()
        {
            ApplyDisplay(Choices.Display.WithFrameRateLimit(Cycling.Next(FrameRateLimit.Steps, Choices.Display.FrameRateLimit)));
        }

        // A saved preset takes its quality from Graphics.json as it is now, so retuned presets reach every player.
        // A preset that no longer exists leaves the saved quality as a custom choice.
        private GraphicsChoices FollowPreset(GraphicsChoices saved)
        {
            if (saved.IsCustom)
            {
                return saved;
            }

            return Presets.Contains(saved.PresetName)
                ? GraphicsChoices.FromPreset(Presets.Find(saved.PresetName), saved.Display)
                : saved.WithCustomQuality(saved.Quality);
        }

        private void ApplyQuality(GraphicsQuality quality)
        {
            Apply(Choices.WithCustomQuality(quality));
        }

        private void ApplyDisplay(DisplayChoice display)
        {
            Apply(Choices.WithDisplay(display));
        }

        private void Apply(GraphicsChoices choices)
        {
            Choices = choices;
            _store.Save(Choices);
            Changed?.Invoke();
        }
    }
}
