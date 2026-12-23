using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Stilargo.Core.Rendering;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The lighting page of the Esc menu: the presets, the time of day, a slider per lighting value, and saving the
    /// look. Changes show at once; only a saved look survives the match.
    /// </summary>
    public sealed class LightingMenu
    {
        public const string Title = "Lighting";
        public const string SaveLabel = "Save and use from now on";
        public const string ForgetLabel = "Forget saved look";
        public const string NothingSavedLabel = "No saved look";

        private const float MiddayHour = 12f;
        private const float MinutesPerHour = 60f;
        private static readonly SliderScale HourScale = SliderScale.Even(0f, 23.75f, 0.25f);

        private readonly LightingOptions _options;

        public LightingMenu(LightingOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>Built anew on each call, because saving a look adds a preset.</summary>
        public IReadOnlyList<GraphicsMenuSection> CreateSections()
        {
            return new[] { PresetSection(), SunSection(), AirSection(), PictureSection(), SavingSection() };
        }

        public string TimeLabel
        {
            get
            {
                if (!_options.Hour.HasValue)
                {
                    return "Time of day: not set";
                }

                int minutes = (int)Math.Round(_options.Hour.Value * MinutesPerHour);
                return string.Format(CultureInfo.InvariantCulture, "Time of day: {0}:{1:00}", minutes / (int)MinutesPerHour, minutes % (int)MinutesPerHour);
            }
        }

        private GraphicsMenuSection PresetSection()
        {
            List<GraphicsMenuItem> items = _options.Presets
                .Select(preset => new GraphicsMenuItem(() => PresetLabel(preset), () => _options.PickPreset(preset)))
                .ToList();
            return new GraphicsMenuSection("Presets", items).WithItemsSideBySide();
        }

        private GraphicsMenuSection SunSection()
        {
            var time = new GraphicsMenuSlider(() => TimeLabel, HourScale.StepCount, () => HourScale.StepOf(_options.Hour ?? MiddayHour), step => _options.SetHour(HourScale.ValueAt(step)));
            return Sliders("Sun",
                time,
                Dial(LightingDial.SunHeight, SliderScale.Even(1f, 90f, 1f), "Sun height: {0:0}°"),
                Dial(LightingDial.SunDirection, SliderScale.Even(0f, 355f, 5f), "Sun direction: {0:0}°"),
                Dial(LightingDial.SunBrightness, SliderScale.ByRatio(500f, 130000f, 81), "Sun brightness: {0:0} lux"),
                Dial(LightingDial.SunTemperature, SliderScale.Even(2000f, 12000f, 100f), "Sun colour: {0:0} K"),
                Dial(LightingDial.ShadowSoftness, SliderScale.Even(0f, 10f, 0.5f), "Shadow softness: {0:0.0}"),
                Dial(LightingDial.FillBrightness, SliderScale.Even(0f, 20000f, 250f), "Fill light: {0:0} lux"));
        }

        private GraphicsMenuSection AirSection()
        {
            GraphicsMenuSlider fog = Dial(LightingDial.FogDistance, SliderScale.ByRatio(30f, 3000f, 61), "Haze, seen through for: {0:0} m");
            GraphicsMenuSlider sky = Dial(LightingDial.OvercastSky, SliderScale.Even(0f, 30000f, 500f), "Overcast sky: {0:0} lux (0 = blue sky)");
            return new GraphicsMenuSection("Air", new[] { sky, fog }, new[]
            {
                new GraphicsMenuItem(() => $"Light shafts: {OnOff(_options.IsVolumetricFogEnabled)}", _options.ToggleVolumetricFog),
                new GraphicsMenuItem(() => $"Clouds: {OnOff(_options.AreCloudsEnabled)}", _options.ToggleClouds)
            }).WithItemsSideBySide();
        }

        private GraphicsMenuSection PictureSection()
        {
            return Sliders("Picture",
                Dial(LightingDial.Exposure, SliderScale.Even(-3f, 3f, 0.1f), "Exposure: {0:+0.0;-0.0;0.0} EV"),
                Dial(LightingDial.Saturation, SliderScale.Even(-100f, 100f, 5f), "Saturation: {0:+0;-0;0} %"),
                Dial(LightingDial.Contrast, SliderScale.Even(-100f, 100f, 2f), "Contrast: {0:+0;-0;0} %"),
                Dial(LightingDial.Warmth, SliderScale.Even(-100f, 100f, 5f), "Warmth: {0:+0;-0;0} %"),
                Dial(LightingDial.GoldenTint, SliderScale.Even(0f, 100f, 5f), "Golden tint: {0:0} %"));
        }

        private GraphicsMenuSection SavingSection()
        {
            return new GraphicsMenuSection("Keep this look", new[]
            {
                new GraphicsMenuItem(() => SaveLabel, _options.SaveLook),
                new GraphicsMenuItem(() => _options.HasSavedLook ? ForgetLabel : NothingSavedLabel, ForgetIfSaved)
            });
        }

        private void ForgetIfSaved()
        {
            if (_options.HasSavedLook)
            {
                _options.ForgetSavedLook();
            }
        }

        private GraphicsMenuSlider Dial(LightingDial dial, SliderScale scale, string format)
        {
            return new GraphicsMenuSlider(
                () => string.Format(CultureInfo.InvariantCulture, format, _options.ValueOf(dial)),
                scale.StepCount,
                () => scale.StepOf(_options.ValueOf(dial)),
                step => _options.SetValue(dial, scale.ValueAt(step)));
        }

        private string PresetLabel(LightingPreset preset)
        {
            string name = ReadableName(preset.Name);
            if (preset.Name != _options.PresetName)
            {
                return name;
            }

            return _options.IsTuned ? $"[{name}, changed]" : $"[{name}]";
        }

        // Preset names are JSON-style camelCase: "goldenHour" reads as "Golden hour".
        private static string ReadableName(string name)
        {
            var text = new StringBuilder();
            foreach (char letter in name)
            {
                if (text.Length == 0)
                {
                    text.Append(char.ToUpperInvariant(letter));
                }
                else if (char.IsUpper(letter))
                {
                    text.Append(' ').Append(char.ToLowerInvariant(letter));
                }
                else
                {
                    text.Append(letter);
                }
            }

            return text.ToString();
        }

        private static string OnOff(bool isOn)
        {
            return isOn ? "on" : "off";
        }

        private static GraphicsMenuSection Sliders(string title, params GraphicsMenuSlider[] sliders)
        {
            return new GraphicsMenuSection(title, sliders, Array.Empty<GraphicsMenuItem>());
        }
    }
}
