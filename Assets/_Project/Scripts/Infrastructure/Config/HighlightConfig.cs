using System;
using Stilargo.Core.Selection;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    [Serializable]
    public sealed class HighlightConfig
    {
        public const string FileName = "Highlight.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float outlineWidthPixels = HighlightSettings.DefaultOutlineWidthPixels;
        [SerializeField] private float outlineOpacity = HighlightSettings.DefaultOutlineOpacity;
        [SerializeField] private float brightness = HighlightSettings.DefaultBrightness;
        [SerializeField] private float flashSeconds = HighlightSettings.DefaultFlashSeconds;
        [SerializeField] private float flashPeakOpacity = HighlightSettings.DefaultFlashPeakOpacity;
        [SerializeField] private float pointerPaddingMetres = HighlightSettings.DefaultPointerPaddingMetres;

        public static HighlightSettings Load()
        {
            return ConfigFile.Read<HighlightConfig>(FileName).ToSettings();
        }

        public HighlightSettings ToSettings()
        {
            try
            {
                return new HighlightSettings()
                    .WithOutline(outlineWidthPixels, outlineOpacity, brightness)
                    .WithFlash(flashSeconds, flashPeakOpacity)
                    .WithPointerPadding(pointerPaddingMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
