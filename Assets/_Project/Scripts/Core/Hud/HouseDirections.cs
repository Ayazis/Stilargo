using System;
using System.Numerics;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Hud
{
    /// <summary>Suggests nearby unsearched rooms by number, keeping unseen contents hidden.</summary>
    internal sealed class HouseDirections
    {
        private readonly WalkableInterior _interior;
        private readonly Func<GridPosition, int, Vector3> _point;
        private readonly HouseSearch _search;

        public HouseDirections(WalkableInterior interior, Func<GridPosition, int, Vector3> point, HouseSearch search)
        {
            _interior = interior ?? throw new ArgumentNullException(nameof(interior));
            _point = point ?? throw new ArgumentNullException(nameof(point));
            _search = search ?? throw new ArgumentNullException(nameof(search));
        }

        public RoomRoute NextRoom(RoomSearch current)
        {
            if (!current.IsComplete)
            {
                return null;
            }

            int level = _interior.LayoutOf(current.Floor).Index;
            GridPosition origin = _interior.TargetOf(current.Room);
            int bestDistance = int.MaxValue;
            RoomRoute next = null;
            for (int index = 0; index < current.Floor.Rooms.Count; index++)
            {
                InteriorRoom room = current.Floor.Rooms[index];
                if (!_search.IsAvailable(room))
                {
                    continue;
                }

                GridPosition cell = _interior.TargetOf(room);
                int distance = Math.Abs(cell.X - origin.X) + Math.Abs(cell.Y - origin.Y);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    next = new RoomRoute($"Go to {current.Floor.Name} · Room {index + 1}", _point(cell, level));
                }
            }

            return next;
        }

        public RoomRoute Up(RoomSearch current)
        {
            FloorLayout floor = _interior.LayoutOf(current.Floor);
            StairFlight flight = floor.StairsUp;
            if (flight == null)
            {
                return null;
            }

            return _interior.RoomAt(floor.Index, flight.BottomLanding) == current.Room
                ? new RoomRoute("Take stairs up", _point(flight.TopLanding, floor.Index + 1))
                : new RoomRoute("Go to stairs up", _point(flight.BottomLanding, floor.Index));
        }

        public RoomRoute Down(RoomSearch current)
        {
            FloorLayout floor = _interior.LayoutOf(current.Floor);
            StairFlight flight = floor.StairsDown;
            if (flight == null)
            {
                return null;
            }

            return _interior.RoomAt(floor.Index, flight.TopLanding) == current.Room
                ? new RoomRoute("Take stairs down", _point(flight.BottomLanding, floor.Index - 1))
                : new RoomRoute("Go to stairs down", _point(flight.TopLanding, floor.Index));
        }
    }
}
