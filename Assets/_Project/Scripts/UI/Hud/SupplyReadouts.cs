using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Counts of what the one selected soldier carries, stacked beside the portrait. In the first house only what the
    /// soldier has shows.
    /// </summary>
    internal sealed class SupplyReadouts : VisualElement
    {
        private const float WidthPixels = 165f;

        private readonly HudStyle _style;
        private readonly GearMenu _menu;
        private readonly FirstHousePhase _firstHouse;
        private readonly Label _ammo;
        private readonly Label _bandages;
        private readonly Label _bottles;
        private readonly Label _planks;
        private readonly Label _pack;

        public SupplyReadouts(HudStyle style, GearMenu menu, FirstHousePhase firstHouse)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _firstHouse = firstHouse ?? throw new ArgumentNullException(nameof(firstHouse));
            pickingMode = PickingMode.Ignore;
            this.style.width = WidthPixels;
            this.style.marginRight = style.Settings.WidgetGapPixels;
            _ammo = AddReadout(HudIcon.Ammo, "Rounds");
            _bandages = AddReadout(HudIcon.Bandage, "Bandages");
            _bottles = AddReadout(HudIcon.Bottle, "Bottles");
            _planks = AddReadout(HudIcon.Planks, "Planks");
            _pack = style.CreateSmallLabel(string.Empty);
            Add(_pack);
        }

        public void Refresh()
        {
            SurvivorGear gear = _menu.Gear;
            bool showsAll = !_firstHouse.IsActive;
            HudStyle.SetVisible(this, gear != null && (showsAll || gear.HasFirearm || gear.Reserve > 0 || gear.Packed > 0));
            if (gear == null)
            {
                return;
            }

            Show(_ammo, AmmoText(gear), showsAll || gear.HasFirearm || gear.Reserve > 0);
            Show(_bandages, gear.Bandages.ToString(), showsAll || gear.Bandages > 0);
            Show(_bottles, gear.Bottles.ToString(), showsAll || gear.Bottles > 0);
            Show(_planks, gear.Planks.ToString(), showsAll || gear.Planks > 0);
            HudStyle.SetVisible(_pack, showsAll || !gear.HasSpace);
            _pack.text = $"Pack {gear.Packed}/{gear.Settings.PackSlots}";
        }

        // With a gun in hand: loaded, then spare. Otherwise only the spare rounds count.
        private static string AmmoText(SurvivorGear gear)
        {
            return gear.Equipped == Equipment.Melee ? gear.Reserve.ToString() : $"{gear.Loaded}/{gear.Reserve}";
        }

        private static void Show(Label count, string text, bool isShown)
        {
            count.text = text;
            HudStyle.SetVisible(count.parent, isShown);
        }

        private Label AddReadout(HudIcon icon, string name)
        {
            Label caption = _style.CreateSmallLabel(name);
            caption.style.flexGrow = 1f;
            VisualElement readout = _style.CreateReadout(icon, caption);
            Label count = _style.CreateLabel(string.Empty);
            count.style.color = HudStyle.ToColor(_style.Settings.Palette.Value);
            count.style.unityFontStyleAndWeight = FontStyle.Bold;
            readout.Add(count);
            Add(readout);
            return count;
        }
    }
}
