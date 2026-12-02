using System;
using System.Collections.Generic;
using Stilargo.Core.Injuries;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Hud
{
    /// <summary>What the soldier card shows: the name, condition and skill levels of the one selected soldier.</summary>
    public sealed class SoldierCard
    {
        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, Soldier> _soldierByUnit;
        private readonly IReadOnlyDictionary<ISelectable, SoldierVitals> _vitalsByUnit;

        public SoldierCard(
            UnitSelection selection,
            IReadOnlyDictionary<ISelectable, Soldier> soldierByUnit,
            IReadOnlyDictionary<ISelectable, SoldierVitals> vitalsByUnit)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _soldierByUnit = soldierByUnit ?? throw new ArgumentNullException(nameof(soldierByUnit));
            _vitalsByUnit = vitalsByUnit ?? throw new ArgumentNullException(nameof(vitalsByUnit));
        }

        /// <summary>The soldier to show, or null unless exactly one known soldier is selected.</summary>
        public Soldier Shown
        {
            get
            {
                ISelectable unit = SelectedUnit();
                return unit != null && _soldierByUnit.TryGetValue(unit, out Soldier soldier) ? soldier : null;
            }
        }

        /// <summary>The shown soldier's health and injuries, or null when none is known.</summary>
        public SoldierVitals ShownVitals
        {
            get
            {
                ISelectable unit = SelectedUnit();
                return unit != null && _vitalsByUnit.TryGetValue(unit, out SoldierVitals vitals) ? vitals : null;
            }
        }

        private ISelectable SelectedUnit()
        {
            return _selection.Selected.Count == 1 ? _selection.Selected[0] : null;
        }
    }
}
