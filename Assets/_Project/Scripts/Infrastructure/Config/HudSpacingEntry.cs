using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>spacing</c> section of <c>Hud.json</c>: panel padding, gaps and rounded corners in pixels.</summary>
    [Serializable]
    public sealed class HudSpacingEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float panelPaddingPixels = HudSettings.DefaultPanelPaddingPixels;
        [SerializeField] private float widgetGapPixels = HudSettings.DefaultWidgetGapPixels;
        [SerializeField] private float cornerRadiusPixels = HudSettings.DefaultCornerRadiusPixels;

        public HudSettings ApplyTo(HudSettings settings)
        {
            return settings.WithSpacing(panelPaddingPixels, widgetGapPixels, cornerRadiusPixels);
        }
    }
}
