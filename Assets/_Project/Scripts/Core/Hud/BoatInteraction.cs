using System;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Boats;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>Pointing at the rowing boat: a left click takes everyone selected across, however far they still have to walk to it.</summary>
    public sealed class BoatInteraction : IHouseInteraction
    {
        private readonly BoatCrossing _crossing;
        private readonly UnitSelection _selection;
        private readonly Func<Vector3, bool> _isKnown;

        /// <param name="isKnown">Whether the player has ever seen a point; the way back shouldn't need the boat in sight.</param>
        public BoatInteraction(BoatCrossing crossing, UnitSelection selection, Func<Vector3, bool> isKnown)
        {
            _crossing = crossing ?? throw new ArgumentNullException(nameof(crossing));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _isKnown = isKnown ?? throw new ArgumentNullException(nameof(isKnown));
        }

        public bool IsAvailable => _selection.Selected.Any() && _isKnown(Boat.Place);

        public bool CanClick => _selection.Selected.Any() && !Boat.IsSailing;

        public string ClickText
        {
            get
            {
                if (Boat.IsSailing)
                {
                    return "The boat is on the water";
                }

                return _selection.Selected.Any(unit => Boat.BankOf(unit.Position) == Boat.Mooring) ? "Row across the canal" : "Fetch the boat and row across";
            }
        }

        public bool CanRightClick => false;

        public string DetailText => string.Empty;

        public Vector3 NoiseOrigin => Boat.Place;

        public float NoiseMetres => 0f;

        private IBoat Boat => _crossing.Boat;

        public void Click()
        {
            if (CanClick)
            {
                _crossing.Board(_selection.Selected);
            }
        }

        public bool TryRightClick()
        {
            return false;
        }
    }
}
