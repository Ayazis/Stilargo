using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Orders;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// Soldiers walk through shut doors on their way, opening each as they reach it with the usual small noise.
    /// They leave it open behind them, and a barricaded door still stops them.
    /// </summary>
    public sealed class DoorsOnTheWay : IWayOpener
    {
        // A soldier stops this share of the reach in front of a door, so it is safely within reach.
        private const float StandOffShareOfReach = 0.6f;

        private readonly HouseDoors _doors;
        private readonly Func<Vector3, int> _floorOf;
        private readonly DoorRoute _route;

        /// <param name="walkMetres">The length of the walk between two points as things stand; infinity when there is none.</param>
        public DoorsOnTheWay(HouseDoors doors, Func<Vector3, int> floorOf, Func<Vector3, Vector3, float> walkMetres)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _floorOf = floorOf ?? throw new ArgumentNullException(nameof(floorOf));
            _route = new DoorRoute(doors, walkMetres);
        }

        /// <summary>Where a door made a sound, and how far it carries.</summary>
        public event Action<Vector3, float> NoiseMade;

        public IShutWay FirstShutOnTheWay(Vector3 from, Vector3 to)
        {
            return FirstShutOnTheWay(from, to, Array.Empty<IWayThrough>());
        }

        /// <param name="others">Ways through the walls this walker can also take.</param>
        public IShutWay FirstShutOnTheWay(Vector3 from, Vector3 to, IReadOnlyList<IWayThrough> others)
        {
            float standOff = _doors.Settings.UseReachMetres * StandOffShareOfReach;
            if (!_route.TryFindFirst((from, to), standOff, others, out Door door, out IWayThrough other, out Vector3 standPoint))
            {
                return null;
            }

            return door != null ? new ShutDoorOnTheWay(this, door, standPoint) : other.From(standPoint);
        }

        internal bool TryOpen(Door door, Vector3 from)
        {
            if (!door.IsShut)
            {
                return true;
            }

            bool isInReach = _floorOf(from) == door.Floor && door.Spot.GroundDistanceTo(from) <= _doors.Settings.UseReachMetres;
            if (!isInReach || !door.TryOpen())
            {
                return false;
            }

            NoiseMade?.Invoke(door.Spot.Centre, _doors.Settings.DoorNoiseMetres);
            return true;
        }
    }
}
