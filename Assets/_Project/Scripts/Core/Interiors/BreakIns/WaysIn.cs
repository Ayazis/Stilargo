using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>The ways into the walkable houses from the street, and how many mutants are busy at each.</summary>
    public sealed class WaysIn
    {
        private readonly HouseDoors _doors;
        private readonly HouseWindows _windows;
        private readonly Func<Vector3, InteriorLayout> _houseAt;
        private readonly Dictionary<IWayIn, int> _crowds = new Dictionary<IWayIn, int>();

        /// <param name="houseAt">The house a point is inside, or null outdoors.</param>
        public WaysIn(HouseDoors doors, HouseWindows windows, Func<Vector3, InteriorLayout> houseAt)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _windows = windows ?? throw new ArgumentNullException(nameof(windows));
            _houseAt = houseAt ?? throw new ArgumentNullException(nameof(houseAt));
        }

        public InteriorLayout HouseAt(Vector3 point)
        {
            return _houseAt(point);
        }

        public IEnumerable<IWayIn> DoorsInto(InteriorLayout house)
        {
            return _doors.Of(house).Where(door => door.IsOutside && door.Floor == 0);
        }

        public IEnumerable<IWayIn> DoorsAndWindowsInto(InteriorLayout house)
        {
            return DoorsInto(house).Concat(_windows.Of(house));
        }

        public int CrowdAt(IWayIn way)
        {
            return _crowds.TryGetValue(way, out int count) ? count : 0;
        }

        public void Join(IWayIn way)
        {
            _crowds[way] = CrowdAt(way) + 1;
        }

        public void Leave(IWayIn way)
        {
            _crowds[way] = CrowdAt(way) - 1;
        }
    }
}
