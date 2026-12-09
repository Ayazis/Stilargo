using System;
using System.Collections.Generic;
using System.Globalization;
using Stilargo.Core.Rendering;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The graphics page of the Esc menu: quality, effects and display, each a button that shows the current value and
    /// steps to the next. Changes take effect at once and are saved.
    /// </summary>
    public sealed class GraphicsMenu
    {
        public const string Title = "Graphics";
        public const string CustomPresetName = "Custom";

        private static readonly (GraphicsEffects Effect, string Name)[] EffectNames =
        {
            (GraphicsEffects.BounceLight, "Bounce light (SSGI)"),
            (GraphicsEffects.VolumetricFog, "Volumetric fog"),
            (GraphicsEffects.ContactShadows, "Contact shadows"),
            (GraphicsEffects.AmbientOcclusion, "Ambient occlusion"),
            (GraphicsEffects.Reflections, "Screen-space reflections")
        };

        private readonly GraphicsOptions _options;

        public GraphicsMenu(GraphicsOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            Sections = new[] { QualitySection(), EffectsSection(), DisplaySection() };
        }

        public IReadOnlyList<GraphicsMenuSection> Sections { get; }

        public string PresetLabel => $"Preset: {_options.Choices.PresetName ?? CustomPresetName}";

        public string UpscalerLabel => $"Upscaler: {UpscalerName(_options.EffectiveUpscaler)}";

        public string RenderScaleLabel
        {
            get
            {
                float percent = _options.Choices.Quality.Upscaling.RenderScalePercent;
                string scale = $"{RenderScaleSteps.NameOf(percent)} ({Percent(percent)})";
                return _options.EffectiveUpscaler == Upscaler.Off ? $"Render scale: {scale}, unused without upscaler" : $"Render scale: {scale}";
            }
        }

        public string ShadowLabel => $"Shadow quality: {_options.Choices.Quality.Shadows}";

        public string ResolutionLabel => $"Resolution: {_options.Choices.Display.Size}";

        public string WindowModeLabel => $"Window: {_options.Choices.Display.Mode}";

        public string FrameRateLabel => $"Frame rate: {FrameRateName(_options.Choices.Display.FrameRateLimit)}";

        public string EffectLabel(GraphicsEffects effect)
        {
            string state = _options.Choices.Quality.IsOn(effect) ? "on" : "off";
            return $"{NameOf(effect)}: {state}";
        }

        private GraphicsMenuSection QualitySection()
        {
            return new GraphicsMenuSection("Quality", new[]
            {
                new GraphicsMenuItem(() => PresetLabel, _options.NextPreset),
                new GraphicsMenuItem(() => UpscalerLabel, _options.NextUpscaler),
                new GraphicsMenuItem(() => RenderScaleLabel, _options.NextRenderScale),
                new GraphicsMenuItem(() => ShadowLabel, _options.NextShadowQuality)
            });
        }

        private GraphicsMenuSection EffectsSection()
        {
            var items = new List<GraphicsMenuItem>();
            foreach ((GraphicsEffects effect, string _) in EffectNames)
            {
                items.Add(new GraphicsMenuItem(() => EffectLabel(effect), () => _options.ToggleEffect(effect)));
            }

            return new GraphicsMenuSection("Effects", items);
        }

        private GraphicsMenuSection DisplaySection()
        {
            return new GraphicsMenuSection("Display", new[]
            {
                new GraphicsMenuItem(() => ResolutionLabel, _options.NextScreenSize),
                new GraphicsMenuItem(() => WindowModeLabel, _options.NextWindowMode),
                new GraphicsMenuItem(() => FrameRateLabel, _options.NextFrameRateLimit)
            });
        }

        private static string NameOf(GraphicsEffects effect)
        {
            foreach ((GraphicsEffects candidate, string name) in EffectNames)
            {
                if (candidate == effect)
                {
                    return name;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(effect), effect, "Not a single graphics effect.");
        }

        private static string UpscalerName(Upscaler upscaler)
        {
            switch (upscaler)
            {
                case Upscaler.Dlss:
                    return "DLSS";
                case Upscaler.Fsr2:
                    return "FSR 2";
                case Upscaler.Off:
                    return "Off (native)";
                default:
                    throw new ArgumentOutOfRangeException(nameof(upscaler), upscaler, "Unknown upscaler.");
            }
        }

        private static string FrameRateName(FrameRateLimit limit)
        {
            if (limit.IsVSync)
            {
                return "VSync";
            }

            return limit.IsCapped ? $"Capped at {limit.CapFramesPerSecond} fps" : "Unlimited";
        }

        private static string Percent(float percent)
        {
            return percent.ToString("0", CultureInfo.InvariantCulture) + " %";
        }
    }
}
