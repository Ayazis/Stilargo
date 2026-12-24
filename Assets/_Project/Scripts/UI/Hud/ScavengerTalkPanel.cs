using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using Stilargo.Core.Scenarios;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The talk with the scavenger, shown while a soldier stands close: their line with a button per answer.</summary>
    internal sealed class ScavengerTalkPanel : VisualElement
    {
        private readonly ScavengerTalk _talk;
        private readonly Dictionary<ScavengerChoice, Button> _answers = new Dictionary<ScavengerChoice, Button>();

        public ScavengerTalkPanel(HudStyle hudStyle, ScavengerTalk talk)
        {
            if (hudStyle == null)
            {
                throw new ArgumentNullException(nameof(hudStyle));
            }

            _talk = talk ?? throw new ArgumentNullException(nameof(talk));
            Label line = hudStyle.CreateLabel(ScavengerTalk.Line);
            line.style.unityTextAlign = TextAnchor.MiddleCenter;
            line.style.marginBottom = hudStyle.Settings.PanelPaddingPixels;
            Add(line);
            VisualElement row = HudStyle.CreateRow();
            row.style.justifyContent = Justify.Center;
            foreach (ScavengerChoice answer in ScavengerTalk.Answers)
            {
                Button button = hudStyle.CreateActionButton(string.Empty, () => _talk.Answer(answer));
                _answers.Add(answer, button);
                row.Add(button);
            }

            Add(row);
        }

        /// <summary>Hides the panel that holds this element while nobody talks.</summary>
        public void Refresh()
        {
            HudStyle.SetVisible(parent, _talk.IsOpen);
            foreach (KeyValuePair<ScavengerChoice, Button> answer in _answers)
            {
                answer.Value.text = _talk.AnswerText(answer.Key);
                answer.Value.SetEnabled(_talk.CanAnswer(answer.Key));
            }
        }
    }
}
