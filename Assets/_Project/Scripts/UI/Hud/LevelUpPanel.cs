using System;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The player's recent level-ups, one line each; hidden while there are none.</summary>
    internal sealed class LevelUpPanel : VisualElement
    {
        private const string LineBreak = "\n";

        private readonly LevelUpNotices _notices;
        private readonly Label _lines;
        private int _shownRevision = -1;
        private readonly HudStyle _style;

        public LevelUpPanel(HudStyle style, LevelUpNotices notices)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _notices = notices ?? throw new ArgumentNullException(nameof(notices));
            _lines = _style.CreateLabel(string.Empty);
            Add(_lines);
        }

        /// <summary>Ages the notices and shows or hides the panel that holds this element.</summary>
        public void Refresh(float deltaSeconds)
        {
            _notices.Tick(deltaSeconds);
            if (_notices.Revision == _shownRevision)
            {
                return;
            }

            _shownRevision = _notices.Revision;
            parent.style.display = _notices.Lines.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _lines.text = string.Join(LineBreak, _notices.Lines);
        }
    }
}
