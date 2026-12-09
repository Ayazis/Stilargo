using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Places the town's storytelling detail by rule: grime at the foot of building fronts, puddles, stains and moss
    /// on road cells, clutter on the pavement by house fronts, and smoke from some chimneys. The same layout and seed
    /// always give the same plan.
    /// </summary>
    public sealed class StreetDetailPlanner
    {
        private const float Half = 0.5f;
        private const float FullTurnDegrees = 360f;
        private const float QuarterTurnDegrees = 90f;

        private readonly StreetDetailSettings _settings;

        public StreetDetailPlanner(StreetDetailSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public StreetDetailPlan Plan(CityLayout layout, int seed)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var plan = new StreetDetailPlan();
            if (!_settings.IsEnabled)
            {
                return plan;
            }

            var random = new Random(seed);
            foreach (Plot plot in layout.Plots)
            {
                PlanBuilding(plot, layout.CellSize, random, plan);
            }

            foreach (GridPosition cell in layout.RoadCells())
            {
                PlanRoadCell(cell, layout.CellSize, random, plan);
            }

            plan.WallFootReachMetres = _settings.WallFootReachMetres;

            return plan;
        }

        /// <summary>Compass yaw of a front facing <paramref name="facing"/>: 0 north, 90 east.</summary>
        public static float YawOf(Facing facing)
        {
            switch (facing)
            {
                case Facing.East:
                    return QuarterTurnDegrees;
                case Facing.South:
                    return QuarterTurnDegrees * 2f;
                case Facing.West:
                    return QuarterTurnDegrees * 3f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Adds dirt along the foot of each of a building's four walls to <paramref name="plan"/>: one strip per wall,
        /// centred on it and facing away. The footprint comes from the built model (its walls, not its plot).
        /// Nothing when the wall foot is turned off or the planner is disabled.
        /// </summary>
        public void AddWallFoot(StreetDetailPlan plan, Footprint footprint)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (!_settings.IsEnabled || _settings.WallFootReachMetres <= 0f)
            {
                return;
            }

            float midX = (footprint.MinX + footprint.MaxX) * Half;
            float midZ = (footprint.MinZ + footprint.MaxZ) * Half;
            plan.WallFoot.Add(new StreetDetailSpot(midX, footprint.MaxZ, YawOf(Facing.North), footprint.Width, 0));
            plan.WallFoot.Add(new StreetDetailSpot(footprint.MaxX, midZ, YawOf(Facing.East), footprint.Depth, 0));
            plan.WallFoot.Add(new StreetDetailSpot(midX, footprint.MinZ, YawOf(Facing.South), footprint.Width, 0));
            plan.WallFoot.Add(new StreetDetailSpot(footprint.MinX, midZ, YawOf(Facing.West), footprint.Depth, 0));
        }

        private void PlanBuilding(Plot plot, float cellSize, Random random, StreetDetailPlan plan)
        {
            if (!plot.HasBuilding)
            {
                return;
            }

            FrontEdge front = FrontEdge.Of(plot, cellSize);
            if (random.NextDouble() < _settings.WallGrimeShare)
            {
                plan.WallGrime.Add(new StreetDetailSpot(front.CentreX, front.CentreZ, front.YawDegrees, front.LengthMetres, 0));
            }

            if (plot.Use != PlotUse.House)
            {
                return;
            }

            if (_settings.ClutterKinds.Count > 0 && random.NextDouble() < _settings.ClutterChancePerHouse)
            {
                float along = (float)(random.NextDouble() - Half) * front.LengthMetres * Half;
                (float x, float z) = front.PointOut(along, _settings.ClutterOffsetMetres);
                plan.Clutter.Add(new StreetDetailSpot(x, z, front.YawDegrees, 0f, random.Next(_settings.ClutterKinds.Count)));
            }

            if (random.NextDouble() < _settings.ChimneySmokeShare)
            {
                float centreX = (plot.Area.Min.X + (plot.Area.Width * Half)) * cellSize;
                float centreZ = (plot.Area.Min.Y + (plot.Area.Height * Half)) * cellSize;
                plan.ChimneySmoke.Add(new StreetDetailSpot(centreX, centreZ, 0f, 0f, 0));
            }
        }

        private void PlanRoadCell(GridPosition cell, float cellSize, Random random, StreetDetailPlan plan)
        {
            TryAddGroundDecal(cell, cellSize, random, plan, GroundDecalKind.Puddle, _settings.PuddleChancePerRoadCell);
            TryAddGroundDecal(cell, cellSize, random, plan, GroundDecalKind.Stain, _settings.StainChancePerRoadCell);
            TryAddGroundDecal(cell, cellSize, random, plan, GroundDecalKind.Moss, _settings.MossChancePerRoadCell);
        }

        private void TryAddGroundDecal(GridPosition cell, float cellSize, Random random, StreetDetailPlan plan, GroundDecalKind kind, float chance)
        {
            if (random.NextDouble() >= chance)
            {
                return;
            }

            float x = (cell.X + (float)random.NextDouble()) * cellSize;
            float z = (cell.Y + (float)random.NextDouble()) * cellSize;
            float size = _settings.MinGroundDecalMetres + ((float)random.NextDouble() * (_settings.MaxGroundDecalMetres - _settings.MinGroundDecalMetres));
            float yaw = (float)random.NextDouble() * FullTurnDegrees;
            plan.GroundDecals.Add(new StreetDetailSpot(x, z, yaw, size, (int)kind));
        }
    }
}
