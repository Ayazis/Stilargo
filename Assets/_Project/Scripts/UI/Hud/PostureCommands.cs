using System;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Orders;

namespace Stilargo.UI.Hud
{
    /// <summary>How the selected soldiers move, and the thrown pebble that draws mutants away.</summary>
    internal sealed class PostureCommands : CommandRow
    {
        private readonly StealthOrders _orders;
        private readonly CommandSlot _stand;
        private readonly CommandSlot _crouch;
        private readonly CommandSlot _prone;
        private readonly CommandSlot _lure;

        public PostureCommands(HudStyle style, StealthOrders orders)
            : base(style)
        {
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            _stand = AddSlot(Palette.Button, () => orders.Choose(Posture.Standing)).WithLook(HudIcon.Stand, "Stand");
            _crouch = AddSlot(Palette.Button, () => orders.Choose(Posture.Crouched)).WithLook(HudIcon.Crouch, "Crouch").WithKey("Ctrl");
            _prone = AddSlot(Palette.Button, () => orders.Choose(Posture.Prone)).WithLook(HudIcon.Prone, "Prone").WithKey("Z");
            _lure = AddSlot(Palette.Button, orders.AimDistraction);
        }

        public override void Refresh()
        {
            if (!_orders.HasSelection)
            {
                ClearSlots();
                return;
            }

            Show(_stand, Posture.Standing);
            Show(_crouch, Posture.Crouched);
            Show(_prone, Posture.Prone);
            _lure.WithLook(HudIcon.Distract, LureCaption());
            _lure.SetUsed(true);
            _lure.SetUsable(_orders.CanDistract);
            _lure.MarkActive(_orders.IsAiming && !_orders.IsAimingBottle);
        }

        private string LureCaption()
        {
            if (_orders.Cooldown > 0f)
            {
                return $"{Math.Ceiling(_orders.Cooldown)} s";
            }

            return _orders.IsAiming ? "Cancel" : "Distract";
        }

        private void Show(CommandSlot slot, Posture posture)
        {
            slot.SetUsed(true);
            slot.MarkActive(_orders.IsActive(posture));
        }
    }
}
