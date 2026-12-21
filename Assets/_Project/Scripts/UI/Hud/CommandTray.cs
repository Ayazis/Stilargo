using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The orders in the lower right corner: rows of fixed places. Rows with nothing to order are left out.</summary>
    internal sealed class CommandTray : VisualElement
    {
        private readonly IReadOnlyList<CommandRow> _rows;

        public CommandTray(IReadOnlyList<CommandRow> rows)
        {
            _rows = rows ?? throw new ArgumentNullException(nameof(rows));
            foreach (CommandRow row in rows)
            {
                Add(row);
            }
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            bool isUsed = false;
            foreach (CommandRow row in _rows)
            {
                row.Refresh();
                HudStyle.SetVisible(row, row.IsUsed);
                isUsed |= row.IsUsed;
            }

            HudStyle.SetVisible(parent, isUsed);
        }
    }
}
