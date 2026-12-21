using System;
using System.Collections.Generic;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Hud;

namespace Stilargo.UI.Hud
{
    /// <summary>One place per stance for the selected units; the shared stance shows as chosen.</summary>
    internal sealed class StanceCommands : CommandRow
    {
        // In the order of StanceMenu.Options: aggressive, defensive, hold.
        private static readonly HudIcon[] Icons = { HudIcon.Aggressive, HudIcon.Defensive, HudIcon.Hold };

        private readonly StanceMenu _menu;
        private readonly Func<bool> _hasUse;
        private readonly List<CommandSlot> _stances = new List<CommandSlot>();

        public StanceCommands(HudStyle style, StanceMenu menu, Func<bool> hasUse)
            : base(style)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _hasUse = hasUse ?? throw new ArgumentNullException(nameof(hasUse));
            for (int index = 0; index < menu.Options.Count; index++)
            {
                IStance stance = menu.Options[index];
                _stances.Add(AddSlot(Palette.Button, () => menu.Choose(stance))
                    .WithLook(Icons[index], stance.Name)
                    .WithKey((index + 1).ToString()));
            }

            // Keeps the row as wide as the others.
            AddSlot(Palette.Button, null);
        }

        public override void Refresh()
        {
            if (!_menu.HasSelection || !_hasUse())
            {
                ClearSlots();
                return;
            }

            for (int index = 0; index < _stances.Count; index++)
            {
                _stances[index].SetUsed(true);
                _stances[index].MarkActive(_menu.IsActive(_menu.Options[index]));
            }
        }
    }
}
