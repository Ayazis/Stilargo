using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Gameplay.Orders;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// What the selected soldiers can do with their packs and hands: bandage, throw a bottle, reload, knock out.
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
            _reload = AddSlot(Palette.Button, menu.Reload);
            _knockOut = AddSlot(Palette.Button, stealth.KnockOut).WithLook(HudIcon.Knockout, "Knock out");
        }

        public override void Refresh()
        {
            List<SurvivorGear> squad = _menu.SquadGear.ToList();
            if (squad.Count == 0)
            {
                ClearSlots();
                return;
            }

            bool showsAll = !_firstHouse.IsActive;
            bool canReload = squad.Any(gear => gear.CanReload);
            float reloadLeft = squad.Max(gear => gear.ReloadLeft);
            _bandage.SetUsed(showsAll || squad.Any(gear => gear.Bandages > 0));
            _bandage.SetUsable(_menu.CanHeal);
            _bottle.WithLook(HudIcon.Bottle, _stealth.IsAimingBottle ? "Cancel" : "Throw");
            _bottle.SetUsed(showsAll || squad.Any(gear => gear.Bottles > 0));
            _bottle.SetUsable(_stealth.CanThrowBottle);
            _bottle.MarkActive(_stealth.IsAimingBottle);
            _reload.WithLook(HudIcon.Reload, reloadLeft > 0f && !canReload ? $"{reloadLeft:0.0} s" : "Reload");
            _reload.SetUsed(showsAll || canReload || reloadLeft > 0f);
            _reload.SetUsable(canReload);
            _knockOut.SetUsed(showsAll || _stealth.CanKnockOut);
            _knockOut.SetUsable(_stealth.CanKnockOut);
        }
    }
}
