using System;
using Stilargo.Core.Performance;
using UnityEngine;

namespace Stilargo.UI.Hud
{
    /// <summary>Shows the frame rate and frame times in the bottom-right corner of the screen.</summary>
    public sealed class FrameRateOverlay : MonoBehaviour
    {
        private const float WidthPixels = 380f;
        private const float HeightPixels = 28f;
        private const float MarginPixels = 10f;
        private const int FontSizePixels = 18;
        private const string TextFormat = "{0:0} fps  {1:0.0} ms  (worst {2:0.0} ms){3}";
        private const string VSyncNote = "  VSync";

        private FrameRateMeter _meter;
        private GUIStyle _style;
        private string _text = string.Empty;

        public void Construct(FrameRateMeter meter)
        {
            _meter = meter ?? throw new ArgumentNullException(nameof(meter));
        }

        private void Update()
        {
            // Unscaled, so pausing the game does not stop the measurement.
            if (_meter == null || !_meter.AddFrame(Time.unscaledDeltaTime))
            {
                return;
            }

            FrameRateSample sample = _meter.Latest;
            string vSync = QualitySettings.vSyncCount > 0 ? VSyncNote : string.Empty;
            _text = string.Format(TextFormat, sample.FramesPerSecond, sample.AverageFrameMilliseconds, sample.WorstFrameMilliseconds, vSync);
        }

        private void OnGUI()
        {
            if (_text.Length == 0)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box) { fontSize = FontSizePixels, alignment = TextAnchor.MiddleCenter };
            }

            var area = new Rect(Screen.width - WidthPixels - MarginPixels, Screen.height - HeightPixels - MarginPixels, WidthPixels, HeightPixels);
            GUI.Box(area, _text, _style);
        }
    }
}
