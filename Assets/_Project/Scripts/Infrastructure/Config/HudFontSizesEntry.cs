using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>fontSizes</c> section of <c>Hud.json</c>, in pixels.</summary>
    [Serializable]
    public sealed class HudFontSizesEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int normalPixels = HudSettings.DefaultFontSizePixels;
        [SerializeField] private int smallPixels = HudSettings.DefaultSmallFontSizePixels;
        [SerializeField] private int resultPixels = HudSettings.DefaultResultFontSizePixels;

        public HudSettings ApplyTo(HudSettings settings)
        {
            return settings.WithFontSizes(normalPixels, smallPixels, resultPixels);
        }
    }
}
