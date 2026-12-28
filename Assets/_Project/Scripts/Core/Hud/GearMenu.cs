using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Injuries;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// What the selected survivors do with their gear: everyone who can follows a weapon, reload, bandage or strike order.
    /// Counts and handing things over are for a single one. A handoff always rechecks the named recipient at click time.
    /// </summary>
    public sealed class GearMenu
    {
        private const float HandoffMetres = 2.5f;
        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, UnitCombat> _units;
        private readonly IReadOnlyDictionary<ISelectable, SoldierVitals> _vitals;
        private IReadOnlyDictionary<ISelectable, Soldier> _soldiers;
        private Func<Vector3, Vector3, bool> _clear;
        private TeamShelters _shelters;
        private Wallet _wallet;

        public GearMenu(UnitSelection selection, IReadOnlyDictionary<ISelectable, UnitCombat> units,
            IReadOnlyDictionary<ISelectable, SoldierVitals> vitals)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _vitals = vitals ?? throw new ArgumentNullException(nameof(vitals));
        }

        public GearMenu WithTeam(IReadOnlyDictionary<ISelectable, Soldier> soldiers, Func<Vector3, Vector3, bool> clear)
        {
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            _clear = clear ?? throw new ArgumentNullException(nameof(clear));
            return this;
        }

        public GearMenu WithShelters(TeamShelters shelters, Wallet wallet)
        {
            _shelters = shelters ?? throw new ArgumentNullException(nameof(shelters));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            return this;
        }

        private ISelectable Single => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;
        private UnitCombat Combat => Single != null && _units.TryGetValue(Single, out UnitCombat unit)
            && _vitals[Single].IsAlive ? unit : null;

        /// <summary>The gear of the one selected survivor; null for a squad.</summary>
        public SurvivorGear Gear => Combat?.Gear;

        /// <summary>The gear of every selected survivor who can fight.</summary>
        public IEnumerable<SurvivorGear> SquadGear => Squad.Select(unit => _units[unit].Gear);

        public bool CanHeal => Squad.Any(NeedsOwnBandage);
        public bool CanStrike => Squad.Any(unit => TargetOf(unit) != null);
        public float StrikeLeft => Squad.Select(unit => _units[unit].StrikeLeft).DefaultIfEmpty().Max();

        private IEnumerable<ISelectable> Squad => _selection.Selected
            .Where(unit => _units.TryGetValue(unit, out UnitCombat combat) && combat.Gear != null && _vitals[unit].IsAlive);
        public bool AtShelter => Gear != null && _shelters != null && _shelters.IsNear(Single.Position);
        public bool CanBuy => AtShelter && _wallet.CanAfford(Gear.Settings.AmmoPrice)
            && Gear.Settings.ReserveLimit - Gear.Reserve >= Gear.Settings.Magazine;

        public void BuyAmmo()
        {
            if (CanBuy)
            {
                Gear.TryBuyAmmo(_wallet);
            }
        }

        public void Equip(Equipment weapon)
        {
            foreach (SurvivorGear gear in SquadGear)
            {
                gear.Equip(weapon);
            }
        }

        public void Reload()
        {
            foreach (SurvivorGear gear in SquadGear)
            {
                gear.Reload();
            }
        }

        public void Heal()
        {
            foreach (ISelectable unit in Squad.Where(NeedsOwnBandage))
            {
                _units[unit].Gear.TryBandage(_vitals[unit]);
            }
        }

        public void Strike()
        {
            foreach (ISelectable unit in Squad)
            {
                _units[unit].TryStrike(unit.Position, TargetOf(unit));
            }
        }

        private bool NeedsOwnBandage(ISelectable unit)
        {
            return _units[unit].Gear.Bandages > 0 && _vitals[unit].NeedsTreatment;
        }

        private ICombatTarget TargetOf(ISelectable unit)
        {
            return _units[unit].NearestInReach(unit.Position);
        }

        public ISelectable Neighbour()
        {
            if (Gear == null || _clear == null)
            {
                return null;
            }

            ISelectable nearest = null;
            float best = HandoffMetres;
            foreach (ISelectable unit in _units.Keys)
            {
                if (unit == Single || !_vitals[unit].IsAlive || _units[unit].Gear == null)
                {
                    continue;
                }

                float distance = Vector3.Distance(Single.Position, unit.Position);
                if (distance <= best && _clear(Single.Position, unit.Position))
                {
                    nearest = unit;
                    best = distance;
                }
            }

            return nearest;
        }

        public string NameOf(ISelectable recipient)
        {
            return _soldiers[recipient].Name;
        }

        public SurvivorGear Recipient(ISelectable recipient)
        {
            return recipient != null && recipient == Neighbour() ? _units[recipient].Gear : null;
        }

        public void ShareAmmo(ISelectable recipient)
        {
            SurvivorGear other = Recipient(recipient);
            if (other != null)
            {
                Gear.ShareRounds(other);
            }
        }

        public void ShareBandage(ISelectable recipient)
        {
            SurvivorGear other = Recipient(recipient);
            if (other != null)
            {
                Gear.GiveBandage(other);
            }
        }

        public void SharePistol(ISelectable recipient)
        {
            SurvivorGear other = Recipient(recipient);
            if (other != null)
            {
                Gear.GivePistol(other);
            }
        }
    }
}
