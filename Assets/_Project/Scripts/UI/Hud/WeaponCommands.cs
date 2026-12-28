using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Gameplay.Orders;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Which weapon the selected soldiers hold, and the strike. The strike becomes a silent takedown behind a calm
    /// mutant. In the first house only what they have and can do now shows.
    /// </summary>
    internal sealed class WeaponCommands : CommandRow
    {
        private readonly GearMenu _menu;
        private readonly StealthOrders _stealth;
        private readonly FirstHousePhase _firstHouse;
        private readonly CommandSlot _melee;
        private readonly CommandSlot _pistol;
        private readonly CommandSlot _rifle;
        private readonly CommandSlot _strike;

        public WeaponCommands(HudStyle style, GearMenu menu, StealthOrders stealth, FirstHousePhase firstHouse)
            : base(style)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _stealth = stealth ?? throw new ArgumentNullException(nameof(stealth));
            _firstHouse = firstHouse ?? throw new ArgumentNullException(nameof(firstHouse));
            _melee = AddSlot(Palette.AttackButton, () => menu.Equip(Equipment.Melee));
            _pistol = AddSlot(Palette.AttackButton, () => menu.Equip(Equipment.Pistol));
            _rifle = AddSlot(Palette.AttackButton, () => menu.Equip(Equipment.Rifle));
            _strike = AddSlot(Palette.AttackButton, Strike);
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
            bool hasKnife = squad.Any(gear => gear.HasKnife);
            bool hasPistol = squad.Any(gear => gear.HasPistol);
            bool hasRifle = squad.Any(gear => gear.HasRifle);
            ShowWeapons(hasKnife);
            _melee.SetUsed(showsAll || hasKnife || hasPistol || hasRifle);
            _pistol.SetUsed(showsAll || hasPistol);
            _pistol.SetUsable(hasPistol);
            _rifle.SetUsed(showsAll || hasRifle);
            _rifle.SetUsable(hasRifle);
            _melee.MarkActive(squad.All(gear => gear.Equipped == Equipment.Melee));
            _pistol.MarkActive(squad.All(gear => gear.Equipped == Equipment.Pistol));
            _rifle.MarkActive(squad.All(gear => gear.Equipped == Equipment.Rifle));
            RefreshStrike(hasKnife, showsAll);
        }

        private void ShowWeapons(bool hasKnife)
        {
            _pistol.WithLook(WeaponPicture.Revolver, "Pistol");
            _rifle.WithLook(WeaponPicture.Rifle, "Rifle");
            if (hasKnife)
            {
                _melee.WithLook(WeaponPicture.Knife, "Knife");
                return;
            }

            _melee.WithLook(HudIcon.Fists, "Fists");
        }

        private void RefreshStrike(bool hasKnife, bool showsAll)
        {
            if (_stealth.CanAmbush)
            {
                _strike.WithLook(WeaponPicture.Knife, "Takedown");
                _strike.SetUsed(true);
                _strike.SetUsable(true);
                return;
            }

            bool isRecovering = !_menu.CanStrike && _menu.StrikeLeft > 0f;
            _strike.WithLook(HudIcon.Strike, isRecovering ? $"{_menu.StrikeLeft:0.0} s" : hasKnife ? "Stab" : "Punch");
            _strike.SetUsed(showsAll || _menu.CanStrike || isRecovering);
            _strike.SetUsable(_menu.CanStrike);
        }

        private void Strike()
        {
            if (_stealth.CanAmbush)
            {
                _stealth.Ambush();
                return;
            }

            _menu.Strike();
        }
    }
}
