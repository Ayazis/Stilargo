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
        public const float DefaultRightColumnWidthPixels = 400f;
        public const float DefaultPanelPaddingPixels = 8f;
        public const float DefaultWidgetGapPixels = 4f;
        public const float DefaultCornerRadiusPixels = 4f;
        public const int DefaultFontSizePixels = 18;
        public const int DefaultSmallFontSizePixels = 14;
        public const int DefaultResultFontSizePixels = 28;
        public const float DefaultPauseMenuWidthPixels = 320f;
        public const float DefaultPortraitSizePixels = 150f;
        public const float DefaultCommandSlotHeightPixels = 80f;
        public const float DefaultWeaponPopupWidthPixels = 520f;
        public const float DefaultWeaponPopupPicturePixels = 180f;
        public const string DefaultFontFamily = "Bahnschrift";
        public const float DefaultFindingsSeconds = 6f;
        public const int DefaultMaxFindNotices = 4;
        public const bool DefaultHidesTownInFirstHouse = true;
        public const float DefaultPhotoModeTabSeconds = 2.5f;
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

        /// <summary>True keeps the town panels and the advanced gear hidden until the first house is left.</summary>
        public bool HidesTownInFirstHouse { get; private set; } = DefaultHidesTownInFirstHouse;

        public float PauseMenuWidthPixels { get; private set; } = DefaultPauseMenuWidthPixels;

        /// <summary>Side of the square soldier portrait in the lower left.</summary>
        public float PortraitSizePixels { get; private set; } = DefaultPortraitSizePixels;

        /// <summary>Height of one button in the command tray in the lower right; four fill the tray's width.</summary>
        public float CommandSlotHeightPixels { get; private set; } = DefaultCommandSlotHeightPixels;

        /// <summary>Width of the popup that introduces a found weapon.</summary>
        public float WeaponPopupWidthPixels { get; private set; } = DefaultWeaponPopupWidthPixels;

        /// <summary>Side of the square weapon picture in that popup.</summary>
        public float WeaponPopupPicturePixels { get; private set; } = DefaultWeaponPopupPicturePixels;

        /// <summary>An installed font's family name. The HUD falls back to Unity's own font when it is missing.</summary>
        public string FontFamily { get; private set; } = DefaultFontFamily;

        public HudPalette Palette { get; private set; } = new HudPalette();

        /// <summary>How long the finds of a search stay on screen.</summary>
        public float FindingsSeconds { get; private set; } = DefaultFindingsSeconds;

        /// <summary>How long the folded photo mode menu's tab stays once the pointer rests; 0 keeps it on screen.</summary>
        public float PhotoModeTabSeconds { get; private set; } = DefaultPhotoModeTabSeconds;

        public HudSettings WithPhotoModeTabSeconds(float seconds)
        {
            PhotoModeTabSeconds = RequireNonNegative(seconds, nameof(seconds));
            return this;
        }

        public HudSettings WithHidesTownInFirstHouse(bool hides)
        {
            HidesTownInFirstHouse = hides;
            return this;
        }

        /// <summary>How many find popups can show at once; a new one pushes out the oldest.</summary>
        public int MaxFindNotices { get; private set; } = DefaultMaxFindNotices;

        public HudSettings WithMaxFindNotices(int count)
        {
            MaxFindNotices = RequirePositive(count, nameof(count));
            return this;
        }

        public HudSettings WithFindingsSeconds(float seconds)
        {
            FindingsSeconds = RequirePositive(seconds, nameof(seconds));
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

        public HudSettings WithPortraitSize(float pixels)
        {
            PortraitSizePixels = RequirePositive(pixels, nameof(pixels));
            return this;
        }

        public HudSettings WithCommandSlotHeight(float pixels)
        {
            CommandSlotHeightPixels = RequirePositive(pixels, nameof(pixels));
            return this;
        }

        public HudSettings WithWeaponPopup(float widthPixels, float picturePixels)
        {
            WeaponPopupWidthPixels = RequirePositive(widthPixels, nameof(widthPixels));
            WeaponPopupPicturePixels = RequirePositive(picturePixels, nameof(picturePixels));
            if (picturePixels >= widthPixels)
            {
                throw new ArgumentOutOfRangeException(nameof(picturePixels), picturePixels, "The picture must be narrower than the popup.");
            }

            return this;
        }

        public HudSettings WithFontFamily(string familyName)
        {
            if (string.IsNullOrWhiteSpace(familyName))
            {
                throw new ArgumentException("Name an installed font, like Bahnschrift.", nameof(familyName));
            }

            FontFamily = familyName;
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
