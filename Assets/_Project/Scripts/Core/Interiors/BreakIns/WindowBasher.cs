using System;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>One mutant against the window it picked as its way in; it leaves windows it only passes by alone.</summary>
    public sealed class WindowBasher : Basher<HouseWindow>
    {
        public WindowBasher(DoorSettings settings, BreakIn breakIn)
            : base(settings, state => PickedInReach(state, settings, breakIn))
        {
            if (breakIn == null)
            {
                throw new ArgumentNullException(nameof(breakIn));
            }
        }

        private static HouseWindow PickedInReach(BasherState state, DoorSettings settings, BreakIn breakIn)
        {
            return breakIn.Target is HouseWindow window && window.KeepsMutantsOut
                && window.Spot.GroundDistanceTo(state.Position) <= settings.BashReachMetres ? window : null;
        }
    }
}
