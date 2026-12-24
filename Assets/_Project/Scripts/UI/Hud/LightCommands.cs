using System;
using Stilargo.Gameplay.Orders;

namespace Stilargo.UI.Hud
{
    /// <summary>The flashlight's switch, marked while it is on. Without a flashlight the row stays away.</summary>
    internal sealed class LightCommands : CommandRow
    {
        private readonly StealthOrders _orders;
        private readonly CommandSlot _light;

        public LightCommands(HudStyle style, StealthOrders orders)
            : base(style)
        {
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            _light = AddSlot(Palette.Button, orders.ToggleLight).WithLook(HudIcon.Light, "Light").WithKey("L");

            // Empty places keep the button as wide as those in the other rows.
            AddSlot(Palette.Button, () => { });
            AddSlot(Palette.Button, () => { });
            AddSlot(Palette.Button, () => { });
        }

        public override void Refresh()
        {
            _light.SetUsed(_orders.HasFlashlight);
            _light.MarkActive(_orders.IsLightSwitchedOn);
        }
    }
}
