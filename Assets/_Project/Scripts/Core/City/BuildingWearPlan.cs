using System.Collections.Generic;

namespace Stilargo.Core.City
{
    /// <summary>Everything <see cref="BuildingWearPlanner"/> placed for one town, as ground points; heights come from the roofs.</summary>
    public sealed class BuildingWearPlan
    {
        /// <summary>Moss patches on roofs: the patch centre, a random yaw and its size.</summary>
        public List<StreetDetailSpot> RoofMoss { get; } = new List<StreetDetailSpot>();
    }
}
