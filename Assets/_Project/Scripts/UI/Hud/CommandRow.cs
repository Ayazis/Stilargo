using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Four fixed places in the command tray that belong together.</summary>
    internal abstract class CommandRow : VisualElement
    {
        private readonly HudStyle _style;
        private readonly List<CommandSlot> _slots = new List<CommandSlot>();

        protected CommandRow(HudStyle style)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            this.style.flexDirection = FlexDirection.Row;
        }

        /// <summary>False when every place is empty, so the tray can leave the row out.</summary>
        public bool IsUsed => _slots.Exists(slot => slot.IsUsed);

        protected HudPalette Palette => _style.Settings.Palette;

        public abstract void Refresh();

        protected CommandSlot AddSlot(HudColor face, Action onClick)
        {
            var slot = new CommandSlot(_style, face, onClick);
            _slots.Add(slot);
            Add(slot);
            return slot;
        }

        protected void ClearSlots()
        {
            foreach (CommandSlot slot in _slots)
            {
                slot.SetUsed(false);
            }
        }
    }
}
