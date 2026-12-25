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

        public const string ApplyResolutionLabel = "Apply resolution";

        private readonly GraphicsOptions _options;
        private int? _pendingScreenSizeStep;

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

        public string WaterLabel => $"Water: {WaterName(_options.Choices.Quality.Water)}";

        /// <summary>The size the slider shows: the pending pick if there is one, else the current size.</summary>
        public string ResolutionLabel
        {
            get
            {
                if (!HasPendingResolution)
                {
                    return $"Resolution: {_options.Choices.Display.Size}";
                }

                return $"Resolution: {_options.ScreenSizeAtStep(ResolutionStep)} (not applied yet)";
            }
        }

        private bool HasPendingResolution => _pendingScreenSizeStep.HasValue && _pendingScreenSizeStep.Value != _options.ScreenSizeStep;

        private int ResolutionStep => _pendingScreenSizeStep ?? _options.ScreenSizeStep;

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
                new GraphicsMenuItem(() => ShadowLabel, _options.NextShadowQuality),
                new GraphicsMenuItem(() => WaterLabel, _options.NextWaterQuality)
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

        private void ApplyResolution()
        {
            if (_pendingScreenSizeStep.HasValue)
            {
                _options.SetScreenSizeStep(_pendingScreenSizeStep.Value);
            }

            _pendingScreenSizeStep = null;
        }

        private GraphicsMenuSection DisplaySection()
        {
            var resolution = new GraphicsMenuSlider(() => ResolutionLabel, _options.ScreenSizeStepCount, () => ResolutionStep, step => _pendingScreenSizeStep = step);
            return new GraphicsMenuSection("Display", new[] { resolution }, new[]
            {
                new GraphicsMenuItem(() => ApplyResolutionLabel, ApplyResolution),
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

        private static string WaterName(WaterQuality water)
        {
            switch (water)
            {
                case WaterQuality.Basic:
                    return "Basic";
                case WaterQuality.High:
                    return "High (real waves)";
                case WaterQuality.Ultra:
                    return "Ultra (finest waves)";
                default:
                    throw new ArgumentOutOfRangeException(nameof(water), water, "Unknown water quality.");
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
