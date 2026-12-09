using System.Collections.Generic;

namespace Stilargo.Core.City
{
    /// <summary>Everything <see cref="StreetDetailPlanner"/> placed for one town.</summary>
    public sealed class StreetDetailPlan
    {
        /// <summary>Grime along the foot of building fronts; size is the strip's width, yaw faces the street.</summary>
        public List<StreetDetailSpot> WallGrime { get; } = new List<StreetDetailSpot>();

        /// <summary>Puddles, stains and moss on the streets; variant is a <see cref="GroundDecalKind"/>.</summary>
        public List<StreetDetailSpot> GroundDecals { get; } = new List<StreetDetailSpot>();

        /// <summary>Props by house fronts; variant indexes the configured clutter kinds.</summary>
        public List<StreetDetailSpot> Clutter { get; } = new List<StreetDetailSpot>();

        /// <summary>
        /// Dirt and moss on the ground along the foot of a wall; one per wall: size is the wall's length, yaw faces away
        /// from the building. Added per building by <see cref="StreetDetailPlanner.AddWallFoot"/>.
        /// </summary>
        public List<StreetDetailSpot> WallFoot { get; } = new List<StreetDetailSpot>();

        /// <summary>How far each <see cref="WallFoot"/> strip reaches out over the ground, in metres.</summary>
        public float WallFootReachMetres { get; internal set; }

        /// <summary>Plot centres of houses with a smoking chimney.</summary>
        public List<StreetDetailSpot> ChimneySmoke { get; } = new List<StreetDetailSpot>();
    }
}
