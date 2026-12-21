using System;
using Stilargo.Core.Performance;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Shows the frame rate and frame times in the upper left corner.</summary>
    internal sealed class FrameRateReadout : VisualElement
    {
        private const string TextFormat = "{0:0} fps  {1:0.0} ms  (worst {2:0.0} ms){3}";
        private const string VSyncNote = "  VSync";
        private const float PaddingPixels = 4f;

        private readonly FrameRateMeter _meter;
        private readonly Label _text;

        public FrameRateReadout(HudStyle style, FrameRateMeter meter)
        {
            if (style == null)
            {
                throw new ArgumentNullException(nameof(style));
            }

            _meter = meter ?? throw new ArgumentNullException(nameof(meter));
            pickingMode = PickingMode.Ignore;
            this.style.alignItems = Align.FlexStart;
            this.style.marginBottom = style.Settings.WidgetGapPixels;
            VisualElement well = style.CreateWell();
            HudStyle.SetPadding(well, PaddingPixels);
            _text = style.CreateSmallLabel(string.Empty);
            well.Add(_text);
            Add(well);
            HudStyle.SetVisible(this, false);
        }

        /// <summary>Counts one frame; call every frame.</summary>
        public void Tick()
        {
            // Unscaled, so pausing the game does not stop the measurement.
            if (!_meter.AddFrame(Time.unscaledDeltaTime))
            {
                return;
            }

            FrameRateSample sample = _meter.Latest;
            string vSync = QualitySettings.vSyncCount > 0 ? VSyncNote : string.Empty;
            _text.text = string.Format(TextFormat, sample.FramesPerSecond, sample.AverageFrameMilliseconds, sample.WorstFrameMilliseconds, vSync);
            HudStyle.SetVisible(this, true);
        }
    }
}
