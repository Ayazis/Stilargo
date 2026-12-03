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

        public TrainingPanel(TrainingMenu menu)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _button = HudStyle.CreateButton(menu.ButtonText, () => _menu.Cycle());
            Add(_button);
            Add(HudStyle.CreateLabel(HintText));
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
