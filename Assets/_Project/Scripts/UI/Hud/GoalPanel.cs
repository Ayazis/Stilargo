using System;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Top middle: what the scenario asks for now, with how to do it and what is running out below it.</summary>
    internal sealed class GoalPanel : VisualElement
    {
        private const float HintWidthPixels = 760f;

        private readonly IGoalLine _goal;
        private readonly Label _text;
        private readonly Label _hint;
        private readonly Label _status;

        public GoalPanel(HudStyle hudStyle, IGoalLine goal)
        {
            if (hudStyle == null)
            {
                throw new ArgumentNullException(nameof(hudStyle));
            }

            _goal = goal ?? throw new ArgumentNullException(nameof(goal));
            pickingMode = PickingMode.Ignore;
            _text = hudStyle.CreateLabel(string.Empty);
            _text.style.unityTextAlign = TextAnchor.MiddleCenter;
            _hint = hudStyle.CreateSmallLabel(string.Empty);
            _hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _hint.style.whiteSpace = WhiteSpace.Normal;
            _hint.style.maxWidth = HintWidthPixels;
            _hint.style.alignSelf = Align.Center;
            _status = hudStyle.CreateSmallLabel(string.Empty);
            _status.style.unityTextAlign = TextAnchor.MiddleCenter;
            Add(_text);
            Add(_hint);
            Add(_status);
        }

        /// <summary>Hides the panel that holds this element while there is nothing to say.</summary>
        public void Refresh()
        {
            _text.text = _goal.GoalText;
            _hint.text = _goal.HintText;
            _status.text = _goal.StatusText;
            HudStyle.SetVisible(_hint, _hint.text.Length > 0);
            HudStyle.SetVisible(_status, _status.text.Length > 0);
            HudStyle.SetVisible(parent, _text.text.Length > 0);
        }
    }
}
