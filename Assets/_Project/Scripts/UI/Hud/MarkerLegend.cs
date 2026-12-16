using System;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// What the rings drawn in the world mean (known owners, last-known enemies, sound pulses), plus how to start a
    /// capture. Its colours come from <c>Hud.json</c>; the markers themselves keep their own colours.
    /// </summary>
    internal sealed class MarkerLegend : VisualElement
    {
        public const string OwnRingText = "Your building (known owner)";
        public const string RivalRingText = "Rival building (as last seen)";
        public const string LastKnownText = "Enemy last seen here";
        public const string SoundPulseText = "Sound heard";
        private const string FerryHint = "Right-click the far bank to take a boat.";
        private const float SwatchSizePixels = 12f;

        public MarkerLegend(HudStyle style)
        {
            if (style == null)
            {
                throw new ArgumentNullException(nameof(style));
            }

            HudPalette palette = style.Settings.Palette;
            AddRow(style, palette.OwnRing, OwnRingText);
            AddRow(style, palette.RivalRing, RivalRingText);
            AddRow(style, palette.LastKnownRing, LastKnownText);
            AddRow(style, palette.SoundPulse, SoundPulseText);
            Add(style.CreateSmallLabel(FortifyMenu.ClaimHint));
            Add(style.CreateSmallLabel(FerryHint));
        }

        private void AddRow(HudStyle style, HudColor color, string text)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.pickingMode = PickingMode.Ignore;
            row.Add(CreateSwatch(style, color));
            row.Add(style.CreateSmallLabel(text));
            Add(row);
        }

        private static VisualElement CreateSwatch(HudStyle style, HudColor color)
        {
            var swatch = new VisualElement();
            swatch.pickingMode = PickingMode.Ignore;
            swatch.style.width = SwatchSizePixels;
            swatch.style.height = SwatchSizePixels;
            swatch.style.marginRight = style.Settings.WidgetGapPixels;
            swatch.style.borderTopLeftRadius = SwatchSizePixels;
            swatch.style.borderTopRightRadius = SwatchSizePixels;
            swatch.style.borderBottomLeftRadius = SwatchSizePixels;
            swatch.style.borderBottomRightRadius = SwatchSizePixels;
            swatch.style.backgroundColor = HudStyle.ToColor(color);
            return swatch;
        }
    }
}
