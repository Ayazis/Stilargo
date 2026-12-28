using System.Numerics;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>
    /// The climb itself, as the next stretch of a soldier's walk. The rest of the way is looked for once they are across,
    /// because a shut door behind the window may still be in it.
    /// </summary>
    internal sealed class ClimbOnTheWay : IShutWay
    {
        private readonly WindowClimbing _climbing;
        private readonly ISelectable _unit;

        public ClimbOnTheWay(WindowClimbing climbing, ISelectable unit, Vector3 farLanding)
        {
            _climbing = climbing;
            _unit = unit;
            StandPoint = farLanding;
        }

        public Vector3 StandPoint { get; }

        public bool TryOpen(Vector3 from)
        {
            return !_climbing.IsGoingThrough(_unit);
        }
    }
}
