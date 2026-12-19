using System;
using System.Numerics;
using Stilargo.Core.Orders;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// Soldiers open a shut door that stands between them and where they were sent, with the usual small noise.
    /// They leave it open behind them, and a barricaded door still stops them.
    /// </summary>
    public sealed class DoorsOnTheWay : IWayOpener
    {
        private readonly HouseDoors _doors;
        private readonly Func<Vector3, int> _floorOf;

        public DoorsOnTheWay(HouseDoors doors, Func<Vector3, int> floorOf)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _floorOf = floorOf ?? throw new ArgumentNullException(nameof(floorOf));
        }

        /// <summary>Where a door made a sound, and how far it carries.</summary>
        public event Action<Vector3, float> NoiseMade;

        public bool TryOpenWay(Vector3 from, Vector3 to)
        {
            Door door = _doors.NearestShut(from, _floorOf(from), _doors.Settings.UseReachMetres);
            if (door == null || door.Spot.SideOf(to) == door.Spot.SideOf(from) || !door.TryOpen())
            {
                return false;
            }

            NoiseMade?.Invoke(door.Spot.Centre, _doors.Settings.DoorNoiseMetres);
            return true;
        }
    }
}
