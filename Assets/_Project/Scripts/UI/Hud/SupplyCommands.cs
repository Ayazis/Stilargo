using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Gameplay.Orders;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// What the one selected soldier can do with the pack and their hands: bandage, throw a bottle, reload, knock out.
    /// In the first house only what can be used shows.
    /// </summary>
    internal sealed class SupplyCommands : CommandRow
    {
        private readonly GearMenu _menu;
        private readonly StealthOrders _stealth;
        private readonly FirstHousePhase _firstHouse;
        private readonly CommandSlot _bandage;
        private readonly CommandSlot _bottle;
        private readonly CommandSlot _reload;
        private readonly CommandSlot _knockOut;

        public SupplyCommands(HudStyle style, GearMenu menu, StealthOrders stealth, FirstHousePhase firstHouse)
            : base(style)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _stealth = stealth ?? throw new ArgumentNullException(nameof(stealth));
            _firstHouse = firstHouse ?? throw new ArgumentNullException(nameof(firstHouse));
            _bandage = AddSlot(Palette.Button, menu.Heal).WithLook(HudIcon.Bandage, "Bandage");
            _bottle = AddSlot(Palette.Button, stealth.AimBottle);
            _reload = AddSlot(Palette.Button, () => menu.Gear?.Reload());
            _knockOut = AddSlot(Palette.Button, stealth.KnockOut).WithLook(HudIcon.Knockout, "Knock out");
        }

        public override void Refresh()
        {
            SurvivorGear gear = _menu.Gear;
            if (gear == null)
            {
                ClearSlots();
                return;
            }

            bool showsAll = !_firstHouse.IsActive;
            _bandage.SetUsed(showsAll || gear.Bandages > 0);
            _bandage.SetUsable(_menu.CanHeal);
            _bottle.WithLook(HudIcon.Bottle, _stealth.IsAimingBottle ? "Cancel" : "Throw");
            _bottle.SetUsed(showsAll || gear.Bottles > 0);
            _bottle.SetUsable(gear.Bottles > 0 && _stealth.CanDistract);
            _bottle.MarkActive(_stealth.IsAimingBottle);
            _reload.WithLook(HudIcon.Reload, gear.IsReloading ? $"{gear.ReloadLeft:0.0} s" : "Reload");
            _reload.SetUsed(showsAll || gear.CanReload || gear.IsReloading);
            _reload.SetUsable(gear.CanReload);
            _knockOut.SetUsed(showsAll || _stealth.CanKnockOut);
            _knockOut.SetUsable(_stealth.CanKnockOut);
        }
    }
}
