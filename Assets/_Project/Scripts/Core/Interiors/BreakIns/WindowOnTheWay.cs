using System.Numerics;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>A window one soldier can climb through on the way to somewhere else.</summary>
    internal sealed class WindowOnTheWay : IWayThrough, IShutWay
    {
        private readonly WindowClimbing _climbing;
        private readonly ISelectable _unit;
        private readonly HouseWindow _window;

        public WindowOnTheWay(WindowClimbing climbing, ISelectable unit, HouseWindow window)
        {
            _climbing = climbing;
            _unit = unit;
            _window = window;
        }

        public Crossing Crossing => _climbing.CrossingOf(_window);

        public Vector3 StandPoint { get; private set; }

        public IShutWay From(Vector3 standPoint)
        {
            StandPoint = standPoint;
            return this;
        }

        public bool TryOpen(Vector3 from)
        {
            return _climbing.TryPassThrough(_unit, _window);
        }
    }
}
