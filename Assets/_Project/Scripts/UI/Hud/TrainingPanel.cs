using System;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The selected house's training toggle; hidden while no house of the player's is selected.</summary>
    internal sealed class TrainingPanel : VisualElement
    {
        private const string HintText = "Garrisoned soldiers train, but lose their window and roof cover.";

        private readonly TrainingMenu _menu;
        private readonly Button _button;
        private readonly HudStyle _style;

        public TrainingPanel(HudStyle style, TrainingMenu menu)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _button = _style.CreateButton(menu.ButtonText, () => _menu.Cycle());
            Add(_button);
            Add(_style.CreateLabel(HintText));
        }

        public void Refresh()
        {
            bool hasHouse = _menu.HasHouse;
            VisualElement panel = parent;
            if (panel != null)
            {
                panel.style.display = hasHouse ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _button.text = _menu.ButtonText;
        }
    }
}
