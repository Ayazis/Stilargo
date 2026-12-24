using System;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the one selected soldier can peek past nearby: shut doors, doorways, windows and corners.</summary>
    public sealed class PeekMenu
    {
        private readonly UnitSelection _selection;
        private readonly Peeking _peeking;
        private Func<IPeekPlace, bool> _isVisible = place => true;

        public PeekMenu(UnitSelection selection, Peeking peeking, PeekPlaces places)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _peeking = peeking ?? throw new ArgumentNullException(nameof(peeking));
            Places = places ?? throw new ArgumentNullException(nameof(places));
        }

        public PeekPlaces Places { get; }

        public DoorSettings Settings => _peeking.Settings;

        public bool IsPeeking => _peeking.IsPeeking;

        /// <summary>What the running peek shows; null while nobody peeks.</summary>
        public PeekView View => _peeking.View;

        /// <summary>What is being peeked past; null while nobody peeks.</summary>
        public IPeekPlace Place => IsPeeking ? _peeking.Place : null;

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        /// <summary>Only places the player can see right now can be peeked past, e.g. on the floor the cutaway shows.</summary>
        public PeekMenu WithSight(Func<IPeekPlace, bool> isVisible)
        {
            _isVisible = isVisible ?? throw new ArgumentNullException(nameof(isVisible));
            return this;
        }

        /// <summary>
        /// Peeks past the place pointed at (null for none), else stops the peek going on, else peeks past the nearest
        /// place in reach.
        /// </summary>
        public void Toggle(IPeekPlace pointedAt)
        {
            IPeekPlace place = CanPeek(pointedAt) ? pointedAt : _peeking.Place ?? NearestInReach();
            if (place != null)
            {
                _peeking.Toggle(Selected, place);
            }
        }

        /// <summary>Moves a running peek's view and camera, and ends it when it can't go on.</summary>
        public void Tick(PeekLook look)
        {
            _peeking.Review(Selected);
            _peeking.Look(look);
        }

        /// <summary>What the peek key does at this place; empty when it does nothing.</summary>
        /// <param name="invitation">What peeking is called here, e.g. "Peek past the door".</param>
        public string TextFor(IPeekPlace place, string invitation)
        {
            if (!CanPeek(place))
            {
                return string.Empty;
            }

            return _peeking.Place == place ? "Peeking · A/D moves · W/S tilts · Q/E turns\nV · Stop peeking" : $"V · {invitation}";
        }

        public bool CanPeek(IPeekPlace place)
        {
            ISelectable unit = Selected;
            return place != null && unit != null && GroundDistance(place.Centre, unit.Position) <= Settings.MarkerRangeMetres
                && _isVisible(place) && _peeking.CanPeek(unit, place);
        }

        private IPeekPlace NearestInReach()
        {
            ISelectable unit = Selected;
            return unit == null ? null : Places.All
                .Where(place => _peeking.IsInReach(unit, place) && CanPeek(place))
                .OrderBy(place => GroundDistance(place.Centre, unit.Position))
                .FirstOrDefault();
        }

        private static float GroundDistance(Vector3 from, Vector3 to)
        {
            return Vector2.Distance(new Vector2(from.X, from.Z), new Vector2(to.X, to.Z));
        }
    }
}
