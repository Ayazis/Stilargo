using System;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// Tunable values from <c>Hud.json</c>: how often the panels refresh, where they sit, their spacing, font sizes and
    /// colours. Validated on every change, so an invalid file fails at startup with a clear message.
    /// </summary>
    public sealed class HudSettings
    {
        public const float DefaultRefreshIntervalSeconds = 0.1f;
        public const float DefaultEdgeMarginPixels = 10f;
        public const float DefaultLeftColumnWidthPixels = 320f;
        public const float DefaultRightColumnWidthPixels = 380f;
        public const float DefaultPanelPaddingPixels = 8f;
        public const float DefaultWidgetGapPixels = 4f;
        public const float DefaultCornerRadiusPixels = 4f;
        public const int DefaultFontSizePixels = 18;
        public const int DefaultSmallFontSizePixels = 14;
        public const int DefaultResultFontSizePixels = 28;
        public const float DefaultPauseMenuWidthPixels = 320f;
        private const float MaxRefreshIntervalSeconds = 5f;

        /// <summary>Seconds between text refreshes of the panels; 0 refreshes every frame.</summary>
        public float RefreshIntervalSeconds { get; private set; } = DefaultRefreshIntervalSeconds;

        /// <summary>Space between the screen edge and the HUD.</summary>
        public float EdgeMarginPixels { get; private set; } = DefaultEdgeMarginPixels;

        public float LeftColumnWidthPixels { get; private set; } = DefaultLeftColumnWidthPixels;

        public float RightColumnWidthPixels { get; private set; } = DefaultRightColumnWidthPixels;

        public float PanelPaddingPixels { get; private set; } = DefaultPanelPaddingPixels;

        /// <summary>Space between panels and between buttons.</summary>
        public float WidgetGapPixels { get; private set; } = DefaultWidgetGapPixels;

        public float CornerRadiusPixels { get; private set; } = DefaultCornerRadiusPixels;

        public int FontSizePixels { get; private set; } = DefaultFontSizePixels;

        /// <summary>Secondary lines: room lists, block details, the legend.</summary>
        public int SmallFontSizePixels { get; private set; } = DefaultSmallFontSizePixels;

        /// <summary>The match result in the middle of the screen.</summary>
        public int ResultFontSizePixels { get; private set; } = DefaultResultFontSizePixels;

        public float PauseMenuWidthPixels { get; private set; } = DefaultPauseMenuWidthPixels;

        public HudPalette Palette { get; private set; } = new HudPalette();

        /// <summary>How door and search labels pinned to the world scale with camera distance.</summary>
        public WorldLabelScale WorldLabelScale { get; private set; } = new WorldLabelScale();

        public HudSettings WithWorldLabelScale(WorldLabelScale scale)
        {
            WorldLabelScale = scale ?? throw new ArgumentNullException(nameof(scale));
            return this;
        }

        public HudSettings WithRefreshInterval(float seconds)
        {
            if (!(seconds >= 0f) || seconds > MaxRefreshIntervalSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, $"Must be between 0 and {MaxRefreshIntervalSeconds} seconds.");
            }

            RefreshIntervalSeconds = seconds;
            return this;
        }

        public HudSettings WithLayout(float edgeMarginPixels, float leftColumnWidthPixels, float rightColumnWidthPixels)
        {
            EdgeMarginPixels = RequireNonNegative(edgeMarginPixels, nameof(edgeMarginPixels));
            LeftColumnWidthPixels = RequirePositive(leftColumnWidthPixels, nameof(leftColumnWidthPixels));
            RightColumnWidthPixels = RequirePositive(rightColumnWidthPixels, nameof(rightColumnWidthPixels));
            return this;
        }

        public HudSettings WithPauseMenuWidth(float pixels)
        {
            PauseMenuWidthPixels = RequirePositive(pixels, nameof(pixels));
            return this;
        }

        public HudSettings WithSpacing(float panelPaddingPixels, float widgetGapPixels, float cornerRadiusPixels)
        {
            PanelPaddingPixels = RequireNonNegative(panelPaddingPixels, nameof(panelPaddingPixels));
            WidgetGapPixels = RequireNonNegative(widgetGapPixels, nameof(widgetGapPixels));
            CornerRadiusPixels = RequireNonNegative(cornerRadiusPixels, nameof(cornerRadiusPixels));
            return this;
        }

        public HudSettings WithFontSizes(int normalPixels, int smallPixels, int resultPixels)
        {
            FontSizePixels = RequirePositive(normalPixels, nameof(normalPixels));
            SmallFontSizePixels = RequirePositive(smallPixels, nameof(smallPixels));
            ResultFontSizePixels = RequirePositive(resultPixels, nameof(resultPixels));
            return this;
        }

        public HudSettings WithPalette(HudPalette palette)
        {
            Palette = palette ?? throw new ArgumentNullException(nameof(palette));
            return this;
        }

        private static float RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be zero or more and finite.");
            }

            return value;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be more than zero and finite.");
            }

            return value;
        }

        private static int RequirePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be more than zero.");
            }

            return value;
        }
    }
}
