using System;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Garrison
{
    /// <summary>A garrisoned unit only sees enemies to shoot through its own window's arc; outside a building it sees as usual.</summary>
    public sealed class WindowFireFilter : ITargetFilter
    {
        private readonly IGarrisonSeat _seat;
        private readonly FireArc _arc;

        public WindowFireFilter(IGarrisonSeat seat, FireArc arc)
        {
            _seat = seat ?? throw new ArgumentNullException(nameof(seat));
            _arc = arc ?? throw new ArgumentNullException(nameof(arc));
        }

        public bool Allows(Vector3 unitPosition, ICombatTarget target)
        {
            GarrisonSlot slot = _seat.CurrentSlot;
            return slot == null || target == null || _arc.Covers(slot, target.Position);
        }
    }
}
