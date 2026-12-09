using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The shape of the player's saved <c>GraphicsChoices.json</c>. An empty <c>presetName</c> means a custom choice.
    /// Window mode: fullscreen, borderless or windowed. Frame-rate limit: vsync, unlimited or frames per second.
    /// </summary>
    [Serializable]
    public sealed class GraphicsChoicesConfig
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string presetName = string.Empty;
        [SerializeField] private GraphicsQualityConfig quality = new GraphicsQualityConfig();
        [SerializeField] private int widthPixels;
        [SerializeField] private int heightPixels;
        [SerializeField] private string windowMode = "borderless";
        [SerializeField] private string frameRateLimit = "vsync";

        public static GraphicsChoicesConfig From(GraphicsChoices choices)
        {
            if (choices == null)
            {
                throw new ArgumentNullException(nameof(choices));
            }

            return new GraphicsChoicesConfig
            {
                presetName = choices.PresetName ?? string.Empty,
                quality = GraphicsQualityConfig.From(choices.Quality),
                widthPixels = choices.Display.Size.Width,
                heightPixels = choices.Display.Size.Height,
                windowMode = EnumKeys.KeyOf(choices.Display.Mode),
                frameRateLimit = choices.Display.FrameRateLimit.Key
            };
        }

        /// <exception cref="ArgumentException">A value is missing or out of range.</exception>
        public GraphicsChoices ToChoices()
        {
            var display = new DisplayChoice(
                new ScreenSize(widthPixels, heightPixels),
                EnumKeys.Parse<WindowMode>(windowMode, nameof(windowMode)),
                FrameRateLimit.FromKey(frameRateLimit));
            string preset = string.IsNullOrEmpty(presetName) ? null : presetName;
            return new GraphicsChoices(preset, quality.ToQuality(), display);
        }
    }
}
