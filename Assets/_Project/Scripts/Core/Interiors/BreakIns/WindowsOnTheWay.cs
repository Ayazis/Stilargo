using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>
    /// One soldier's way: through shut doors, and into or out of a house also through a window, when that is shorter or the
    /// doors are locked or barricaded.
    /// </summary>
    public sealed class WindowsOnTheWay : IWayOpener
    {
        private readonly ISelectable _unit;
        private readonly DoorsOnTheWay _doors;
        private readonly WindowClimbing _climbing;
        private readonly Func<Vector3, InteriorLayout> _houseAt;
        private readonly HouseWindows _windows;

        /// <param name="house">The windows of the houses, and the house a point is inside, or null outdoors.</param>
        public WindowsOnTheWay(ISelectable unit, DoorsOnTheWay doors, WindowClimbing climbing, (HouseWindows Windows, Func<Vector3, InteriorLayout> At) house)
        {
            _unit = unit ?? throw new ArgumentNullException(nameof(unit));
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _climbing = climbing ?? throw new ArgumentNullException(nameof(climbing));
            _windows = house.Windows ?? throw new ArgumentNullException(nameof(house));
            _houseAt = house.At ?? throw new ArgumentNullException(nameof(house));
        }

        public IShutWay FirstShutOnTheWay(Vector3 from, Vector3 to)
        {
            return _climbing.TryFindFarLanding(_unit, out Vector3 farLanding)
                ? new ClimbOnTheWay(_climbing, _unit, farLanding)
                : _doors.FirstShutOnTheWay(from, to, WindowsBetween(from, to));
        }

        // Within one house, or from street to street, nobody climbs.
        private IReadOnlyList<IWayThrough> WindowsBetween(Vector3 from, Vector3 to)
        {
            InteriorLayout left = _houseAt(from);
            InteriorLayout entered = _houseAt(to);
            if (left == entered)
            {
                return Array.Empty<IWayThrough>();
            }

            return new[] { left, entered }
                .Where(house => house != null)
                .SelectMany(house => _windows.Of(house))
                .Where(window => _climbing.IsPassableFor(_unit, window))
                .Select(window => new WindowOnTheWay(_climbing, _unit, window))
                .ToList();
        }
    }
}
