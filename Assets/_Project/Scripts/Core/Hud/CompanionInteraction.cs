using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>Pointing at the companion lying in the safe house: a left click walks there, or gives the medicine.</summary>
    public sealed class CompanionInteraction : IHouseInteraction
    {
        private const float ReachMetres = 1.6f;

        private readonly PharmacyRun _run;
        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, UnitCombat> _combat;
        private readonly Vector3 _bed;
        private readonly Func<Vector3, bool> _isVisible;

        public CompanionInteraction(PharmacyRun run, UnitSelection selection, IReadOnlyDictionary<ISelectable, UnitCombat> combat, Vector3 bed, Func<Vector3, bool> isVisible)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _bed = bed;
            _isVisible = isVisible ?? throw new ArgumentNullException(nameof(isVisible));
        }

        public bool IsAvailable => !_run.IsDecided && !_run.Companion.IsTreated && Selected != null && _isVisible(_bed);

        public bool CanClick => HasMedicine && Selected != null && Selected.Orders.IsIdle;

        public string ClickText => HasMedicine ? "Give the medicine" : "Your companion";

        public bool CanRightClick => false;

        public string DetailText => HasMedicine ? string.Empty : "Feverish and too weak to stand. Bandages don't help; only medicine does.";

        public Vector3 NoiseOrigin => _bed;

        public float NoiseMetres => 0f;

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        private bool HasMedicine => _run.HasReached(PharmacyMilestone.MedicineTaken);

        public void Click()
        {
            if (!CanClick)
            {
                return;
            }

            ISelectable unit = Selected;
            if (Vector3.Distance(unit.Position, _bed) > ReachMetres)
            {
                unit.Orders.MoveTo(_bed);
                return;
            }

            if (_combat.TryGetValue(unit, out UnitCombat hands))
            {
                hands.UseHands(HandAction.PickUp, _bed);
            }

            _run.TreatCompanion();
        }

        public bool TryRightClick()
        {
            return false;
        }
    }
}
