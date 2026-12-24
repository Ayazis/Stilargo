using System;
using System.Numerics;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Hud
{
    /// <summary>The ways up and down from a room of one house; only the rooms with a stair landing have any.</summary>
    internal sealed class HouseDirections
    {
        private readonly WalkableInterior _interior;
        private readonly Func<GridPosition, int, Vector3> _point;

        public HouseDirections(WalkableInterior interior, Func<GridPosition, int, Vector3> point)
        {
            _interior = interior ?? throw new ArgumentNullException(nameof(interior));
            _point = point ?? throw new ArgumentNullException(nameof(point));
        }

        public RoomRoute Up(RoomSearch current)
        {
            if (!_interior.Has(current.Floor))
            {
                return null;
            }

            FloorLayout floor = _interior.LayoutOf(current.Floor);
            StairFlight flight = floor.StairsUp;
            return flight != null && _interior.RoomAt(floor.Index, flight.BottomLanding) == current.Room
                ? new RoomRoute("Take stairs up", _point(flight.TopLanding, floor.Index + 1))
                : null;
        }

        public RoomRoute Down(RoomSearch current)
        {
            if (!_interior.Has(current.Floor))
            {
                return null;
            }

            FloorLayout floor = _interior.LayoutOf(current.Floor);
            StairFlight flight = floor.StairsDown;
            return flight != null && _interior.RoomAt(floor.Index, flight.TopLanding) == current.Room
                ? new RoomRoute("Take stairs down", _point(flight.BottomLanding, floor.Index - 1))
                : null;
        }
    }
}
