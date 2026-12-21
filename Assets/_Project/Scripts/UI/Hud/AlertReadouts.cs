using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Gameplay.Orders;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Above the command tray: what the mutants in sight are doing, a group's footstep noise and formation, and advice about the order
    /// at hand. In the first house only news shows, not general advice.
    /// </summary>
    internal sealed class AlertReadouts : VisualElement
    {
        private readonly HudStyle _style;
        private readonly StealthOrders _orders;
        private readonly GearMenu _gear;
        private readonly FirstHousePhase _firstHouse;
        private readonly Label _patrol;
        private readonly Label _footsteps;
        private readonly Label _orderHint;
        private readonly Label _gearHint;
        private readonly Label _formation;
        private FormationLabelView _formationLabel;

        public AlertReadouts(HudStyle style, StealthOrders orders, GearMenu gear, FirstHousePhase firstHouse)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
            _firstHouse = firstHouse ?? throw new ArgumentNullException(nameof(firstHouse));
            pickingMode = PickingMode.Ignore;
            this.style.alignItems = Align.FlexEnd;
            _patrol = AddReadout(HudIcon.Eye);
            _footsteps = AddReadout(HudIcon.Sound);
            _formation = AddReadout(HudIcon.Notice);
            _orderHint = AddReadout(HudIcon.Notice);
            _gearHint = AddReadout(HudIcon.Notice);
        }

        public void UseFormationLabel(FormationLabelView formation)
        {
            _formationLabel = formation != null ? formation : throw new ArgumentNullException(nameof(formation));
        }

        public void Refresh()
        {
            HudStyle.SetVisible(this, _orders.HasSelection);
            if (!_orders.HasSelection)
            {
                return;
            }

            bool showsAll = !_firstHouse.IsActive;
            Show(_patrol, _orders.PatrolStatus, showsAll || _orders.IsMutantInSight);
            Show(_orderHint, _orders.Hint, showsAll || _orders.IsHintNews);
            SurvivorGear gear = _gear.Gear;
            float noiseMetres = _orders.FootstepRadius;

            // The soldier panel already tells how loud a single soldier is.
            Show(_footsteps, $"Footsteps audible within {noiseMetres:0.#} m", gear == null && noiseMetres > 0f);
            bool hasFormation = gear == null && _formationLabel != null;
            Show(_formation, hasFormation ? _formationLabel.Text : string.Empty, hasFormation);
            bool isAimingBottle = _orders.IsAimingBottle;
            Show(
                _gearHint,
                gear == null ? string.Empty : GearHint.For(gear, isAimingBottle),
                gear != null && (showsAll || GearHint.IsUrgent(gear, isAimingBottle)));
        }

        private static void Show(Label label, string text, bool isShown)
        {
            label.text = text;
            HudStyle.SetVisible(label.parent, isShown);
        }

        private Label AddReadout(HudIcon icon)
        {
            Label label = _style.CreateSmallLabel(string.Empty);
            label.style.color = HudStyle.ToColor(_style.Settings.Palette.Text);
            Add(_style.CreateReadout(icon, label));
            return label;
        }
    }
}
