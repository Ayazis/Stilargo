using System.Numerics;
using Stilargo.Core.Orders;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>One shut door a soldier walks up to and opens on the way somewhere else.</summary>
    internal sealed class ShutDoorOnTheWay : IShutWay
    {
        private readonly DoorsOnTheWay _doors;
        private readonly Door _door;

        public ShutDoorOnTheWay(DoorsOnTheWay doors, Door door, Vector3 standPoint)
        {
            _doors = doors;
            _door = door;
            StandPoint = standPoint;
        }

        public Vector3 StandPoint { get; }

        public bool TryOpen(Vector3 from)
        {
            // The same face of the wall, so a door is never worked from behind it.
            return _door.Spot.SideOf(from) == _door.Spot.SideOf(StandPoint) && _doors.TryOpen(_door, from) || !_door.IsShut;
        }
    }
}
