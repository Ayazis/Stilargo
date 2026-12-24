using System;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>A found note, low in the middle of the screen so the room stays in view.</summary>
    internal sealed class NotePanel : VisualElement
    {
        private const float WidthPixels = 560f;

        private readonly NoteReader _notes;
        private readonly Label _text;

        public NotePanel(HudStyle hudStyle, NoteReader notes)
        {
            if (hudStyle == null)
            {
                throw new ArgumentNullException(nameof(hudStyle));
            }

            _notes = notes ?? throw new ArgumentNullException(nameof(notes));
            style.maxWidth = WidthPixels;
            style.alignItems = Align.Center;
            _text = hudStyle.CreateLabel(string.Empty);
            _text.style.whiteSpace = WhiteSpace.Normal;
            _text.style.unityTextAlign = TextAnchor.MiddleCenter;
            _text.style.unityFontStyleAndWeight = FontStyle.Italic;
            _text.style.marginBottom = hudStyle.Settings.PanelPaddingPixels;
            Add(_text);
            Add(hudStyle.CreateActionButton(NoteReader.PutAwayLabel, _notes.PutAway));
        }

        /// <summary>Hides the panel that holds this element while no note is open.</summary>
        public void Refresh()
        {
            _notes.Tick(Time.deltaTime);
            _text.text = _notes.Text;
            HudStyle.SetVisible(parent, _notes.IsOpen);
        }
    }
}
