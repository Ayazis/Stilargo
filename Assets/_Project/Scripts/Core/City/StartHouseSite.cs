using System;

namespace Stilargo.Core.City
{
    /// <summary>Where the start house stands: the open plot it takes over and the cells its walls enclose.</summary>
    public sealed class StartHouseSite
    {
        public StartHouseSite(Plot replaced, GridRect house)
        {
            Replaced = replaced ?? throw new ArgumentNullException(nameof(replaced));
            if (!replaced.Area.Contains(house.Min) || house.XMax > replaced.Area.XMax || house.YMax > replaced.Area.YMax)
            {
                throw new ArgumentException("The house must stand inside the plot it replaces.", nameof(house));
            }

            House = house;
        }

        /// <summary>The field or meadow the house is built on; it is not dressed.</summary>
        public Plot Replaced { get; }

        /// <summary>City cells covered by the house.</summary>
        public GridRect House { get; }
    }
}
