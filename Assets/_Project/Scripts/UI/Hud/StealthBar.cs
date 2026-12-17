using Stilargo.Core.Combat;
using Stilargo.Gameplay.Orders;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    internal sealed class StealthBar : VisualElement
    {
        private readonly HudStyle _style;
        private readonly StealthOrders _orders;
        private readonly Button _stand;
        private readonly Button _crouch;
        private readonly Button _prone;
        private readonly Button _lure;
        private readonly Button _knockOut;
        private readonly Label _hint;
        private readonly Label _noise;
        private readonly Label _patrol;

        public StealthBar(HudStyle style, StealthOrders orders)
        {
            _style = style;
            _orders = orders;
            Add(style.CreateLabel("Stealth"));
            var movement = Row();
            _stand = Action(movement, "Stand", () => orders.Choose(Posture.Standing));
            _crouch = Action(movement, "Crouch", () => orders.Choose(Posture.Crouched));
            _prone = Action(movement, "Prone", () => orders.Choose(Posture.Prone));
            var actions = Row();
            _lure = Action(actions, "Distract", orders.AimDistraction);
            _knockOut = Action(actions, "Knock out", orders.KnockOut);
            _hint = style.CreateSmallLabel(string.Empty);
            _noise = style.CreateSmallLabel(string.Empty);
            _patrol = style.CreateSmallLabel(string.Empty);
            Add(_noise);
            Add(_patrol);
            Add(_hint);
            Refresh();
        }

        public void Refresh()
        {
            HudStyle.SetVisible(this, _orders.HasSelection);
            if (!_orders.HasSelection)
            {
                return;
            }

            _style.MarkActive(_stand, _orders.IsActive(Posture.Standing));
            _style.MarkActive(_crouch, _orders.IsActive(Posture.Crouched));
            _style.MarkActive(_prone, _orders.IsActive(Posture.Prone));
            _lure.SetEnabled(_orders.CanDistract);
            _lure.text = _orders.Cooldown > 0f ? $"Wait {System.Math.Ceiling(_orders.Cooldown)}s"
                : _orders.IsAiming ? "Cancel" : "Distract";
            _style.MarkActive(_lure, _orders.IsAiming);
            _knockOut.SetEnabled(_orders.CanKnockOut);
            float radius = _orders.FootstepRadius;
            _noise.text = radius > 0f ? $"Footsteps audible within {radius:0.#} m" : "Footsteps silent";
            _patrol.text = _orders.PatrolStatus;
            _hint.text = _orders.Hint;
        }

        private VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            Add(row);
            return row;
        }

        private Button Action(VisualElement row, string label, System.Action action)
        {
            Button button = _style.CreateButton(label, action);
            button.style.flexGrow = 1f;
            row.Add(button);
            return button;
        }
    }
}
