using System;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The match result in the middle of the screen, shown once the match is decided.</summary>
    internal sealed class ResultOverlay : VisualElement
    {
        private readonly IMatchReport _match;
        private readonly Label _result;

        public ResultOverlay(HudStyle hudStyle, IMatchReport match)
        {
            if (hudStyle == null)
            {
                throw new ArgumentNullException(nameof(hudStyle));
            }

            _match = match ?? throw new ArgumentNullException(nameof(match));
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.bottom = 0;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            VisualElement panel = hudStyle.CreatePanel();
            panel.pickingMode = PickingMode.Ignore;
            _result = hudStyle.CreateResultLabel(string.Empty);
            panel.Add(_result);
            Add(panel);
            Refresh();
        }

        public void Refresh()
        {
            bool isDecided = _match.IsDecided;
            HudStyle.SetVisible(this, isDecided);
            if (isDecided)
            {
                _result.text = _match.ResultText();
            }
        }
    }
}
