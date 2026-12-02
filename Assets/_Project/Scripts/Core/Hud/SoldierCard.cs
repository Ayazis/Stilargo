using System;
using System.Collections.Generic;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Hud
{
    /// <summary>What the soldier card shows: the name and skill levels of the one selected soldier.</summary>
    public sealed class SoldierCard
    {
        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, Soldier> _soldierByUnit;

        public SoldierCard(UnitSelection selection, IReadOnlyDictionary<ISelectable, Soldier> soldierByUnit)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _soldierByUnit = soldierByUnit ?? throw new ArgumentNullException(nameof(soldierByUnit));
        }

        /// <summary>The soldier to show, or null unless exactly one known soldier is selected.</summary>
        public Soldier Shown
        {
            get
            {
                if (_selection.Selected.Count != 1)
                {
                    return null;
                }

                return _soldierByUnit.TryGetValue(_selection.Selected[0], out Soldier soldier) ? soldier : null;
            }
        }
    }
}
