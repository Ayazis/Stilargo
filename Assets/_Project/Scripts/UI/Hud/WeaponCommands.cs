using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Gameplay.Orders;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Which weapon the one selected soldier holds, and the strike. The strike becomes a silent takedown behind a calm
    /// mutant. In the first house only what the soldier has and can do now shows.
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
            _melee = AddSlot(Palette.AttackButton, () => menu.Gear?.Equip(Equipment.Melee));
            _pistol = AddSlot(Palette.AttackButton, () => menu.Gear?.Equip(Equipment.Pistol));
            _rifle = AddSlot(Palette.AttackButton, () => menu.Gear?.Equip(Equipment.Rifle));
            _strike = AddSlot(Palette.AttackButton, Strike);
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
            ShowWeapons(gear);
            _melee.SetUsed(showsAll || gear.HasKnife || gear.HasFirearm);
            _pistol.SetUsed(showsAll || gear.HasPistol);
            _pistol.SetUsable(gear.HasPistol);
            _rifle.SetUsed(showsAll || gear.HasRifle);
            _rifle.SetUsable(gear.HasRifle);
            _melee.MarkActive(gear.Equipped == Equipment.Melee);
            _pistol.MarkActive(gear.Equipped == Equipment.Pistol);
            _rifle.MarkActive(gear.Equipped == Equipment.Rifle);
            RefreshStrike(gear, showsAll);
        }

        private void ShowWeapons(SurvivorGear gear)
        {
            _pistol.WithLook(WeaponPicture.Revolver, "Pistol");
            _rifle.WithLook(WeaponPicture.Rifle, "Rifle");
            if (gear.HasKnife)
            {
                _melee.WithLook(WeaponPicture.Knife, "Knife");
                return;
            }

            _melee.WithLook(HudIcon.Fists, "Fists");
        }

        private void RefreshStrike(SurvivorGear gear, bool showsAll)
        {
            if (_stealth.CanAmbush)
            {
                _strike.WithLook(WeaponPicture.Knife, "Takedown");
                _strike.SetUsed(true);
                _strike.SetUsable(true);
                return;
            }

            bool isRecovering = _menu.StrikeLeft > 0f;
            _strike.WithLook(HudIcon.Strike, isRecovering ? $"{_menu.StrikeLeft:0.0} s" : gear.HasKnife ? "Stab" : "Punch");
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
