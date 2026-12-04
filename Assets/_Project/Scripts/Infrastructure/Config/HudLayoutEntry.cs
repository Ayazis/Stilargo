using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>layout</c> section of <c>Hud.json</c>: edge margin, column widths and the Esc menu width in pixels.</summary>
    [Serializable]
    public sealed class HudLayoutEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float edgeMarginPixels = HudSettings.DefaultEdgeMarginPixels;
        [SerializeField] private float leftColumnWidthPixels = HudSettings.DefaultLeftColumnWidthPixels;
        [SerializeField] private float rightColumnWidthPixels = HudSettings.DefaultRightColumnWidthPixels;
        [SerializeField] private float pauseMenuWidthPixels = HudSettings.DefaultPauseMenuWidthPixels;

        public HudSettings ApplyTo(HudSettings settings)
        {
            return settings.WithLayout(edgeMarginPixels, leftColumnWidthPixels, rightColumnWidthPixels).WithPauseMenuWidth(pauseMenuWidthPixels);
        }
    }
}
