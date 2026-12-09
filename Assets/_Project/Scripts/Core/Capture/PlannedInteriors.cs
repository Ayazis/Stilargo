using System;
using System.Collections.Generic;
using Stilargo.Core.Garrison;
using Stilargo.Core.Interiors;

namespace Stilargo.Core.Capture
{
    /// <summary>Plans each building's interior once, on first request, and keeps it for the match.</summary>
    public sealed class PlannedInteriors : IBuildingInteriors
    {
        private readonly InteriorPlanner _planner;
        private readonly Dictionary<GarrisonBuilding, BuildingInterior> _interiors = new Dictionary<GarrisonBuilding, BuildingInterior>();

        public PlannedInteriors(InteriorPlanner planner)
        {
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
        }

        public BuildingInterior InteriorOf(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (!_interiors.TryGetValue(building, out BuildingInterior interior))
            {
                interior = _planner.Plan(building);
                _interiors.Add(building, interior);
            }

            return interior;
        }

        public int RoomCountOf(GarrisonBuilding building)
        {
            return InteriorOf(building).RoomCount;
        }
    }
}
