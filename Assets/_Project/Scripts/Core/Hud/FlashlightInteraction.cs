using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>Pointing at the flashlight on the floor: a left click walks there or picks it up.</summary>
    public sealed class FlashlightInteraction : IHouseInteraction
    {
        private readonly FloorFlashlight _flashlight;
        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, UnitCombat> _combat;
        private readonly Func<Vector3, bool> _isVisible;

        public FlashlightInteraction(FloorFlashlight flashlight, UnitSelection selection, IReadOnlyDictionary<ISelectable, UnitCombat> combat, Func<Vector3, bool> isVisible)
        {
            _flashlight = flashlight ?? throw new ArgumentNullException(nameof(flashlight));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _isVisible = isVisible ?? throw new ArgumentNullException(nameof(isVisible));
        }

        public bool IsAvailable => _flashlight.CanBeTakenBy(CombatOf(Selected)) && _isVisible(_flashlight.Position);

        public bool CanClick => IsAvailable && Selected.Orders.IsIdle;

        public string ClickText => "Pick up flashlight";

        public bool CanRightClick => false;

        public string DetailText => string.Empty;

        public Vector3 NoiseOrigin => _flashlight.Position;

        public float NoiseMetres => 0f;

        private ISelectable Selected => _selection.NearestTo(_flashlight.Position, unit => _flashlight.CanBeTakenBy(CombatOf(unit)));

        public void Click()
        {
            if (!CanClick)
            {
                return;
            }

            ISelectable unit = Selected;
            if (!_flashlight.InReach(unit.Position))
            {
                unit.Orders.MoveTo(_flashlight.Position);
                return;
            }

            _flashlight.GiveTo(CombatOf(unit));
        }

        public bool TryRightClick()
        {
            return false;
        }

        private UnitCombat CombatOf(ISelectable unit)
        {
            return unit != null && _combat.TryGetValue(unit, out UnitCombat combat) ? combat : null;
        }
    }
}
