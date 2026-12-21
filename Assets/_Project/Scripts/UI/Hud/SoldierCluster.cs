using System;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The lower left corner: what the one selected soldier carries, beside their portrait.</summary>
    internal sealed class SoldierCluster : VisualElement
    {
        private readonly SupplyReadouts _supplies;
        private readonly SoldierPanel _soldier;

        public SoldierCluster(SupplyReadouts supplies, SoldierPanel soldier)
        {
            _supplies = supplies ?? throw new ArgumentNullException(nameof(supplies));
            _soldier = soldier ?? throw new ArgumentNullException(nameof(soldier));
            style.flexDirection = FlexDirection.Row;
            Add(supplies);
            Add(soldier);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            HudStyle.SetVisible(parent, _soldier.HasSoldier);
            _soldier.Refresh();
            _supplies.Refresh();
        }
    }
}
