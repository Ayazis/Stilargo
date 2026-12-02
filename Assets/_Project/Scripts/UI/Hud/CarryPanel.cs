using System;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The carry button; hidden unless the one selected soldier can pick up or put down a downed teammate.</summary>
    internal sealed class CarryPanel : VisualElement
    {
        private readonly CarryMenu _menu;
        private readonly Button _button;

        public CarryPanel(CarryMenu menu)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _button = HudStyle.CreateButton(menu.ButtonText, () => _menu.Toggle());
            Add(_button);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            bool isShown = _menu.IsShown;
            parent.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
            if (isShown)
            {
                _button.text = _menu.ButtonText;
            }
        }
    }
}
