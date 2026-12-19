using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Orders;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    internal sealed class GearPanel : VisualElement
    {
        private readonly HudStyle _style;
        private readonly GearMenu _menu;
        private readonly StealthOrders _stealth;
        private readonly Label _title;
        private readonly Label _ammo;
        private readonly Label _hint;
        private readonly Button _melee;
        private readonly Button _rifle;
        private readonly Button _pistol;
        private readonly Button _reload;
        private readonly Button _strike;
        private readonly Button _ambush;
        private readonly Button _bandage;
        private readonly Button _bottle;
        private readonly Button _buy;
        private readonly Label _give;
        private readonly VisualElement _sharing;
        private readonly Button _giveAmmo;
        private readonly Button _givePistol;
        private readonly Button _giveBandage;
        private ISelectable _recipient;

        public GearPanel(HudStyle style, GearMenu menu, StealthOrders stealth)
        {
            _style = style;
            _menu = menu;
            _stealth = stealth;
            _title = style.CreateLabel(string.Empty);
            Add(_title);
            VisualElement weapons = Row();
            _melee = ActionButton(weapons, "Fists", () => menu.Gear?.Equip(Equipment.Melee));
            _pistol = ActionButton(weapons, "Pistol", () => menu.Gear?.Equip(Equipment.Pistol));
            _rifle = ActionButton(weapons, "Rifle", () => menu.Gear?.Equip(Equipment.Rifle));
            _ammo = style.CreateLabel(string.Empty);
            Add(_ammo);
            VisualElement combat = Row();
            _strike = ActionButton(combat, "Strike", menu.Strike);
            _ambush = ActionButton(combat, "Silent takedown", stealth.Ambush);
            _reload = ActionButton(combat, "Reload", () => menu.Gear?.Reload());
            VisualElement items = Row();
            _bandage = ActionButton(items, "Bandage", menu.Heal);
            _bottle = ActionButton(items, "Throw bottle", stealth.AimBottle);
            _buy = ActionButton(this, string.Empty, menu.BuyAmmo);
            _hint = style.CreateSmallLabel(string.Empty);
            Add(_hint);
            _give = style.CreateSmallLabel(string.Empty);
            Add(_give);
            _sharing = Row();
            _giveAmmo = ActionButton(_sharing, "Rounds", () => menu.ShareAmmo(_recipient));
            _givePistol = ActionButton(_sharing, "Pistol", () => menu.SharePistol(_recipient));
            _giveBandage = ActionButton(_sharing, "Bandage", () => menu.ShareBandage(_recipient));
            Refresh();
        }

        public void Refresh()
        {
            SurvivorGear gear = _menu.Gear;
            HudStyle.SetVisible(this, gear != null);
            if (gear == null)
            {
                return;
            }

            string planks = gear.Planks > 0 ? $"     ·     Planks ×{gear.Planks}" : string.Empty;
            _title.text = $"Equipment     ·     Pack {gear.Packed}/{gear.Settings.PackSlots}{planks}";
            _melee.text = gear.HasKnife ? "Knife" : "Fists";
            _pistol.SetEnabled(gear.HasPistol);
            _rifle.SetEnabled(gear.HasRifle);
            _style.MarkActive(_melee, gear.Equipped == Equipment.Melee);
            _style.MarkActive(_pistol, gear.Equipped == Equipment.Pistol);
            _style.MarkActive(_rifle, gear.Equipped == Equipment.Rifle);
            RefreshCombat(gear);
            RefreshSupplies(gear);
            RefreshSharing(gear);
        }

        private void RefreshCombat(SurvivorGear gear)
        {
            bool melee = gear.Equipped == Equipment.Melee;
            _ammo.text = melee ? $"Reach {gear.Settings.Reach:0.#} m    ·    Reserve {gear.Reserve}"
                : $"Loaded {gear.Loaded}/{gear.Capacity}    ·    Reserve {gear.Reserve}/{gear.Settings.ReserveLimit}";
            _strike.SetEnabled(_menu.CanStrike);
            bool ambush = _stealth.CanAmbush;
            HudStyle.SetVisible(_ambush, ambush);
            HudStyle.SetVisible(_strike, !ambush);
            _strike.text = _menu.StrikeLeft > 0f ? $"Strike · {_menu.StrikeLeft:0.0}s" : gear.HasKnife ? "Stab" : "Punch";
            _reload.SetEnabled(gear.CanReload);
            _reload.text = gear.IsReloading ? $"Reloading {gear.ReloadLeft:0.0}s" : "Reload";
            _hint.text = Hint(gear);
        }

        private string Hint(SurvivorGear gear)
        {
            if (_stealth.IsAimingBottle)
            {
                return $"Right-click visible ground. Glass carries up to {gear.Settings.BottleNoise:0.#} m.";
            }

            if (gear.IsReloading)
            {
                return "Switch weapons to cancel the reload.";
            }

            if (gear.Equipped == Equipment.Melee)
            {
                return gear.HasKnife ? "Sneak behind a calm mutant for a silent takedown."
                    : "Stand to defend yourself. Sneak to strike on command.";
            }

            if (gear.Loaded == 0)
            {
                return gear.CanReload ? "Empty. Reload or switch weapons." : "Out of rounds. Search cupboards or resupply at a claimed house.";
            }

            return "Crouch or switch to melee to save ammunition.";
        }

        private void RefreshSupplies(SurvivorGear gear)
        {
            _bandage.text = $"Bandage ×{gear.Bandages}";
            _bandage.SetEnabled(_menu.CanHeal);
            _bottle.text = _stealth.IsAimingBottle ? "Cancel throw" : $"Throw bottle ×{gear.Bottles}";
            _bottle.SetEnabled(gear.Bottles > 0 && _stealth.CanDistract);
            _style.MarkActive(_bottle, _stealth.IsAimingBottle);
            HudStyle.SetVisible(_buy, _menu.AtShelter);
            _buy.text = $"Buy {gear.Settings.Magazine} rounds (${gear.Settings.AmmoPrice})";
            _buy.SetEnabled(_menu.CanBuy);
        }

        private void RefreshSharing(SurvivorGear gear)
        {
            _recipient = _menu.Neighbour();
            SurvivorGear other = _menu.Recipient(_recipient);
            HudStyle.SetVisible(_give, other != null);
            HudStyle.SetVisible(_sharing, other != null);
            if (other == null)
            {
                return;
            }

            _give.text = $"Give to {_menu.NameOf(_recipient)}";
            _giveAmmo.SetEnabled(!gear.IsReloading && gear.Reserve > 0 && other.Reserve < other.Settings.ReserveLimit);
            _giveBandage.SetEnabled(gear.Bandages > 0 && other.HasSpace);
            _givePistol.SetEnabled(gear.HasPistol && !gear.IsReloading && !other.HasPistol);
        }

        private VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            Add(row);
            return row;
        }

        private Button ActionButton(VisualElement row, string label, Action action)
        {
            Button button = _style.CreateButton(label, action);
            button.style.flexGrow = 1f;
            row.Add(button);
            return button;
        }
    }
}
