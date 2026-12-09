using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// What the player picked in the graphics menu. <see cref="PresetName"/> is null once a setting was changed by
    /// hand (a custom choice); otherwise the quality is that preset's.
    /// </summary>
    public sealed class GraphicsChoices
    {
        public GraphicsChoices(string presetName, GraphicsQuality quality, DisplayChoice display)
        {
            PresetName = presetName;
            Quality = quality ?? throw new ArgumentNullException(nameof(quality));
            Display = display ?? throw new ArgumentNullException(nameof(display));
        }

        public string PresetName { get; }

        public bool IsCustom => PresetName == null;

        public GraphicsQuality Quality { get; }

        public DisplayChoice Display { get; }

        public static GraphicsChoices FromPreset(GraphicsPreset preset, DisplayChoice display)
        {
            if (preset == null)
            {
                throw new ArgumentNullException(nameof(preset));
            }

            return new GraphicsChoices(preset.Name, preset.Quality, display);
        }

        /// <summary>A changed quality setting makes the choice custom.</summary>
        public GraphicsChoices WithCustomQuality(GraphicsQuality quality)
        {
            return new GraphicsChoices(null, quality, Display);
        }

        /// <summary>Display settings are not part of a preset, so changing them keeps the preset.</summary>
        public GraphicsChoices WithDisplay(DisplayChoice display)
        {
            return new GraphicsChoices(PresetName, Quality, display);
        }
    }
}
