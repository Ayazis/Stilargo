using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>One mutant against the doors: it can't work a handle, so it bashes the nearest shut one in reach.</summary>
    public sealed class DoorBasher : Basher<Door>
    {
        public DoorBasher(HouseDoors doors)
            : base((doors ?? throw new ArgumentNullException(nameof(doors))).Settings,
                state => doors.NearestShut(state.Position, state.Floor, doors.Settings.BashReachMetres))
        {
        }
    }
}
