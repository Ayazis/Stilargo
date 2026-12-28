using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Injuries;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>The carry button: shown when a selected soldier can pick up a downed teammate or a body, or is carrying one.</summary>
    public sealed class CarryMenu
    {
        private const string PickUpText = "Carry wounded";
        private const string PickUpBodyText = "Carry body";
        private const string PutDownText = "Put down";
        private const string HideText = "Hide in cupboard";

        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, ICasualtyCarrier> _carrierByUnit;

        public CarryMenu(UnitSelection selection, IReadOnlyDictionary<ISelectable, ICasualtyCarrier> carrierByUnit)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _carrierByUnit = carrierByUnit ?? throw new ArgumentNullException(nameof(carrierByUnit));
        }

        public bool IsShown
        {
            get
            {
                ICasualtyCarrier carrier = SelectedCarrier();
                return carrier != null && (carrier.IsCarrying || carrier.CanPickUp);
            }
        }

        public string ButtonText
        {
            get
            {
                ICasualtyCarrier carrier = SelectedCarrier();
                if (carrier == null)
                {
                    return PickUpText;
                }

                if (carrier.IsCarrying)
                {
                    return carrier.CanHideBody ? HideText : PutDownText;
                }

                return carrier.HandlesBody ? PickUpBodyText : PickUpText;
            }
        }

        /// <summary>Picks up or puts down; does nothing when the button would be hidden.</summary>
        public void Toggle()
        {
            ICasualtyCarrier carrier = SelectedCarrier();
            if (carrier == null)
            {
                return;
            }

            if (carrier.IsCarrying)
            {
                carrier.PutDown();
            }
            else if (carrier.CanPickUp)
            {
                carrier.PickUp();
            }
        }

        private ICasualtyCarrier SelectedCarrier()
        {
            return _selection.Selected
                .Where(_carrierByUnit.ContainsKey)
                .Select(unit => _carrierByUnit[unit])
                .OrderByDescending(carrier => carrier.IsCarrying)
                .ThenByDescending(carrier => carrier.CanPickUp)
                .FirstOrDefault();
        }
    }
}
