using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Injuries;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Hud
{
    /// <summary>Orders for one survivor. A handoff always rechecks the named recipient at click time.</summary>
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
        public SurvivorGear Gear => Combat?.Gear;
        public bool CanHeal => Gear != null && Gear.Bandages > 0 && _vitals[Single].Current < _vitals[Single].Max;
        public bool CanStrike => Gear != null && Combat.NearestInReach(Single.Position) != null;
        public float StrikeLeft => Combat?.StrikeLeft ?? 0f;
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

        public void Heal()
        {
            if (CanHeal)
            {
                Gear.TryBandage(_vitals[Single]);
            }
        }

        public void Strike()
        {
            if (Gear != null)
            {
                Combat.TryStrike(Single.Position, Combat.NearestInReach(Single.Position));
            }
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
