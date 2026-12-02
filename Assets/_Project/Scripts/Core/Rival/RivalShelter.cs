using System;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Puts units into one of the rival's houses: into its garrison slots while there is room, else into cover
    /// by its door.
    /// </summary>
    public sealed class RivalShelter
    {
        private readonly RivalApproach _door;

        public RivalShelter(ClaimedHouse house)
        {
            House = house ?? throw new ArgumentNullException(nameof(house));
            _door = new RivalApproach(house.Position);
        }

        public ClaimedHouse House { get; }

        /// <summary>Does nothing for a unit already in, or on its way into, the house.</summary>
        public void Take(RivalWorld world, IRivalUnit unit)
        {
            if (unit.IsBoundFor(House.Building))
            {
                return;
            }

            if (House.Building.HasFreeSlot)
            {
                unit.Garrison(House.Building);
                return;
            }

            if (unit.Orders.IsIdle)
            {
                _door.Send(world, unit);
            }
        }
    }
}
