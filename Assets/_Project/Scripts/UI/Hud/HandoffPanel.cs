using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Core.Selection;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Giving supplies to a teammate in reach, and buying rounds at a shelter. Hidden when neither is possible.</summary>
    internal sealed class HandoffPanel : VisualElement
    {
        private readonly HudStyle _style;
        private readonly GearMenu _menu;
        private readonly Label _title;
        private readonly VisualElement _sharing = HudStyle.CreateRow();
        private readonly PlateButton _ammo;
        private readonly PlateButton _pistol;
        private readonly PlateButton _bandage;
        private readonly PlateButton _buy;
        private ISelectable _recipient;

        public HandoffPanel(HudStyle style, GearMenu menu)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _title = style.CreateLabel(string.Empty);
            Add(_title);
            Add(_sharing);
            _ammo = AddShareButton("Rounds", () => menu.ShareAmmo(_recipient));
            _pistol = AddShareButton("Pistol", () => menu.SharePistol(_recipient));
            _bandage = AddShareButton("Bandage", () => menu.ShareBandage(_recipient));
            _buy = style.CreateButton(string.Empty, menu.BuyAmmo);
            Add(_buy);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            SurvivorGear gear = _menu.Gear;
            _recipient = gear == null ? null : _menu.Neighbour();
            SurvivorGear other = gear == null ? null : _menu.Recipient(_recipient);
            bool canShare = other != null;
            bool canBuy = gear != null && _menu.AtShelter;
            HudStyle.SetVisible(parent, canShare || canBuy);
            HudStyle.SetVisible(_title, canShare);
            HudStyle.SetVisible(_sharing, canShare);
            HudStyle.SetVisible(_buy, canBuy);
            if (canShare)
            {
                RefreshSharing(gear, other);
            }

            if (canBuy)
            {
                _buy.text = $"Buy {gear.Settings.Magazine} rounds (${gear.Settings.AmmoPrice})";
                _buy.SetEnabled(_menu.CanBuy);
            }
        }

        private void RefreshSharing(SurvivorGear gear, SurvivorGear other)
        {
            _title.text = $"Give to {_menu.NameOf(_recipient)}";
            _ammo.SetEnabled(!gear.IsReloading && gear.Reserve > 0 && other.Reserve < other.Settings.ReserveLimit);
            _bandage.SetEnabled(gear.Bandages > 0 && other.HasSpace);
            _pistol.SetEnabled(gear.HasPistol && !gear.IsReloading && !other.HasPistol);
        }

        private PlateButton AddShareButton(string label, Action onClick)
        {
            PlateButton button = _style.CreateButton(label, onClick);
            button.style.flexGrow = 1f;
            _sharing.Add(button);
            return button;
        }
    }
}
