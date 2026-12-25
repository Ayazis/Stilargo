using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Hud.json</c>. Defaults match a new <see cref="HudSettings"/>.</summary>
    [Serializable]
    public sealed class HudConfig
    {
        public const string FileName = "Hud.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float refreshIntervalSeconds = HudSettings.DefaultRefreshIntervalSeconds;
        [SerializeField] private HudLayoutEntry layout = new HudLayoutEntry();
        [SerializeField] private HudSpacingEntry spacing = new HudSpacingEntry();
        [SerializeField] private HudFontSizesEntry fontSizes = new HudFontSizesEntry();
        [SerializeField] private string fontFamily = HudSettings.DefaultFontFamily;
        [SerializeField] private float findingsSeconds = HudSettings.DefaultFindingsSeconds;
        [SerializeField] private int maxFindNotices = HudSettings.DefaultMaxFindNotices;
        [SerializeField] private bool hidesTownInFirstHouse = HudSettings.DefaultHidesTownInFirstHouse;
        [SerializeField] private float photoModeTabSeconds = HudSettings.DefaultPhotoModeTabSeconds;
        [SerializeField] private HudColorsEntry colors = new HudColorsEntry();

        public static HudSettings Load()
        {
            return ConfigFile.Read<HudConfig>(FileName).ToSettings();
        }

        public HudSettings ToSettings()
        {
            try
            {
                HudSettings settings = new HudSettings().WithRefreshInterval(refreshIntervalSeconds).WithFindingsSeconds(findingsSeconds).WithMaxFindNotices(maxFindNotices).WithHidesTownInFirstHouse(hidesTownInFirstHouse).WithFontFamily(fontFamily);
                settings.WithPhotoModeTabSeconds(photoModeTabSeconds);
                layout.ApplyTo(settings);
                spacing.ApplyTo(settings);
                fontSizes.ApplyTo(settings);
                return settings.WithPalette(colors.ToPalette());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
