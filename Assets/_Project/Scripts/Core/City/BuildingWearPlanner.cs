using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Places position-based wear on buildings by rule: moss patches scattered over roofs. The same layout and seed
    /// always give the same plan.
    /// </summary>
    public sealed class BuildingWearPlanner
    {
        private const float FullTurnDegrees = 360f;

        private readonly BuildingWearSettings _settings;

        public BuildingWearPlanner(BuildingWearSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public BuildingWearPlan Plan(CityLayout layout, int seed)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var plan = new BuildingWearPlan();
            if (!_settings.IsEnabled)
            {
                return plan;
            }

            var random = new Random(seed);
            foreach (Plot plot in layout.Plots)
            {
                if (plot.HasBuilding)
                {
                    PlanRoofMoss(plot.Area, layout.CellSize, random, plan);
                }
            }

            return plan;
        }

        private void PlanRoofMoss(GridRect area, float cellSize, Random random, BuildingWearPlan plan)
        {
            int patches = random.Next(_settings.MaxRoofMossPatches + 1);
            for (int i = 0; i < patches; i++)
            {
                float x = (area.Min.X + ((float)random.NextDouble() * area.Width)) * cellSize;
                float z = (area.Min.Y + ((float)random.NextDouble() * area.Height)) * cellSize;
                float size = _settings.MinRoofMossMetres + ((float)random.NextDouble() * (_settings.MaxRoofMossMetres - _settings.MinRoofMossMetres));
                float yaw = (float)random.NextDouble() * FullTurnDegrees;
                plan.RoofMoss.Add(new StreetDetailSpot(x, z, yaw, size, 0));
            }
        }
    }
}
