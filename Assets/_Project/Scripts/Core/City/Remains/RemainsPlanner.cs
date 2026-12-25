using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City.Remains
{
    /// <summary>
    /// Decides where the town's remains lie. Groups are placed in order, so list the large ones first: later ones fill the
    /// room left over. Each group rolls its own dice, so changing one leaves where the others may lie alone. The same
    /// layout and seed always give the same plan.
    /// </summary>
    public sealed class RemainsPlanner
    {
        private const float Half = 0.5f;
        private const float FullTurnDegrees = 360f;
        private const float QuarterTurnDegrees = 90f;
        private const float HalfTurnDegrees = 180f;

        // Nothing was left perfectly straight.
        private const float SkewDegrees = 9f;

        // Doors are in the middle of a front and stay free.
        private const float DoorHalfWidthMetres = 1.4f;

        // Along a wall every cell gets its turn, roughly in its middle, so a row of grass has no holes and no heaps.
        private const float NearestInCellShare = 0.25f;
        private const float FarthestInCellShare = 0.75f;
        private const int SeedStep = 7919;

        private static readonly (GridPosition Step, Facing Side)[] Sides =
        {
            (new GridPosition(1, 0), Facing.East),
            (new GridPosition(-1, 0), Facing.West),
            (new GridPosition(0, 1), Facing.North),
            (new GridPosition(0, -1), Facing.South),
        };

        private readonly RemainsSettings _settings;

        public RemainsPlanner(RemainsSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public IReadOnlyList<RemainsSpot> Plan(RemainsSite site, int seed)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            var spots = new List<RemainsSpot>();
            if (!_settings.IsEnabled)
            {
                return spots;
            }

            for (int index = 0; index < _settings.Groups.Count; index++)
            {
                RemainsGroup group = _settings.Groups[index];
                var random = new Random(seed + ((index + 1) * SeedStep));
                foreach (GroundPose pose in Candidates(group, site, random))
                {
                    string model = group.Models[random.Next(group.Models.Count)];
                    if (IsFree(pose, group, spots) && site.KeptClear.All(area => pose.DistanceTo(area) >= _settings.ClearanceMetres))
                    {
                        spots.Add(new RemainsSpot(group, model, pose));
                    }
                }
            }

            return spots;
        }

        private static bool IsFree(GroundPose pose, RemainsGroup group, IEnumerable<RemainsSpot> taken)
        {
            return taken.All(spot => spot.Pose.DistanceTo(pose) >= group.DistanceFrom(spot.Group));
        }

        private static IEnumerable<GroundPose> Candidates(RemainsGroup group, RemainsSite site, Random random)
        {
            switch (group.Place)
            {
                case RemainsPlace.HouseFront:
                    return HouseFronts(group, site, random);
                case RemainsPlace.StreetSide:
                    return StreetSides(group, site, random);
                case RemainsPlace.OpenGround:
                    return OpenGround(group, site.Layout, random);
                case RemainsPlace.Quayside:
                    return Quaysides(group, site, random);
                case RemainsPlace.Roof:
                    return Ridges(group, site, random);
                case RemainsPlace.Chimney:
                    return site.ChimneyTops.Where(top => random.NextDouble() < group.ChancePerSpot);
                case RemainsPlace.CanalBank:
                    return CanalBanks(group, site, random);
                default:
                    throw new InvalidOperationException($"No place planned for {group.Place}.");
            }
        }

        // Every side of a house that borders a street; its front keeps the way to the door free.
        private static IEnumerable<GroundPose> HouseFronts(RemainsGroup group, RemainsSite site, Random random)
        {
            foreach (Plot plot in site.Layout.Plots.Where(plot => plot.HasBuilding))
            {
                foreach (Facing side in Sides.Select(beside => beside.Side))
                {
                    foreach (GroundPose pose in AlongWall(group, site, (plot, side), random))
                    {
                        yield return pose;
                    }
                }
            }
        }

        private static IEnumerable<GroundPose> AlongWall(RemainsGroup group, RemainsSite site, (Plot Plot, Facing Side) wall, Random random)
        {
            float cell = site.Layout.CellSize;
            FrontEdge edge = FrontEdge.Of(wall.Plot.Styled(wall.Plot.Style, wall.Side), cell);
            float outside = site.WallPastPlot(wall.Plot, wall.Side) + group.OffsetMetres;
            float halfLength = edge.LengthMetres * Half;
            float doorHalfWidth = wall.Side == wall.Plot.Front ? DoorHalfWidthMetres : 0f;
            for (float along = -halfLength; along < halfLength; along += cell)
            {
                float spot = along + (cell * Between(random, NearestInCellShare, FarthestInCellShare));
                if (random.NextDouble() >= group.ChancePerSpot || Math.Abs(spot) < doorHalfWidth || spot >= halfLength)
                {
                    continue;
                }

                (float x, float z) = edge.PointOut(spot, outside);
                if (site.Layout.IsRoadAt(x, z))
                {
                    yield return new GroundPose(x, z, edge.YawDegrees + Between(random, -SkewDegrees, SkewDegrees));
                }
            }
        }

        // Only a street at least two cells wide has a side to leave something at, so alleys stay open.
        private static IEnumerable<GroundPose> StreetSides(RemainsGroup group, RemainsSite site, Random random)
        {
            CityLayout layout = site.Layout;
            foreach (GridPosition cell in layout.RoadCells())
            {
                foreach ((GridPosition step, Facing side) in Sides)
                {
                    bool isEdge = !layout.IsRoad(Beside(cell, step, 1)) && layout.IsRoad(Beside(cell, step, -1)) && layout.IsRoad(Beside(cell, step, -2));
                    if (!isEdge || random.NextDouble() >= group.ChancePerSpot || !RunsStraight(layout, (cell, step), group.LengthMetres))
                    {
                        continue;
                    }

                    float wall = site.WallPastPlot(site.PlotAt(Beside(cell, step, 1)), Opposite(side));
                    float fromCentre = (layout.CellSize * Half) - wall - group.OffsetMetres;
                    float x = ((cell.X + Half) * layout.CellSize) + (step.X * fromCentre);
                    float z = ((cell.Y + Half) * layout.CellSize) + (step.Y * fromCentre);
                    float along = StreetDetailPlanner.YawOf(side) + QuarterTurnDegrees + (random.Next(2) * HalfTurnDegrees);
                    yield return new GroundPose(x, z, along + Between(random, -SkewDegrees, SkewDegrees));
                }
            }
        }

        private static IEnumerable<GroundPose> OpenGround(RemainsGroup group, CityLayout layout, Random random)
        {
            IEnumerable<Plot> grounds = layout.Plots.Where(plot => IsOpenGround(plot) && (group.Uses.Count == 0 || group.Uses.Contains(plot.Use)));
            foreach (GridPosition cell in grounds.SelectMany(plot => plot.Area.Cells()))
            {
                if (random.NextDouble() < group.ChancePerSpot)
                {
                    float x = (cell.X + (float)random.NextDouble()) * layout.CellSize;
                    float z = (cell.Y + (float)random.NextDouble()) * layout.CellSize;
                    yield return new GroundPose(x, z, Between(random, 0f, FullTurnDegrees));
                }
            }
        }

        // The street's edge must go on for half the length both ways, or a bus sticks out across a corner.
        private static bool RunsStraight(CityLayout layout, (GridPosition Cell, GridPosition Step) edge, float lengthMetres)
        {
            int reach = (int)Math.Ceiling(lengthMetres * Half / layout.CellSize);
            var along = new GridPosition(edge.Step.Y, edge.Step.X);
            for (int cells = -reach; lengthMetres > 0f && cells <= reach; cells++)
            {
                GridPosition cell = Beside(edge.Cell, along, cells);
                if (!layout.IsRoad(cell) || layout.IsRoad(Beside(cell, edge.Step, 1)))
                {
                    return false;
                }
            }

            return true;
        }

        // A crane's jib hangs over the water, so everything on a quay faces it.
        private static IEnumerable<GroundPose> Quaysides(RemainsGroup group, RemainsSite site, Random random)
        {
            if (!(site.Canal is GroundRect water))
            {
                yield break;
            }

            for (float x = water.MinX; x < water.MaxX; x += site.Layout.CellSize)
            {
                foreach ((float z, float toWater) in new[] { (water.MinZ - group.OffsetMetres, QuarterTurnDegrees), (water.MaxZ + group.OffsetMetres, QuarterTurnDegrees + HalfTurnDegrees) })
                {
                    if (random.NextDouble() < group.ChancePerSpot && site.Layout.IsRoadAt(x, z))
                    {
                        yield return new GroundPose(x, z, toWater + Between(random, -SkewDegrees, SkewDegrees));
                    }
                }
            }
        }

        private static IEnumerable<GroundPose> Ridges(RemainsGroup group, RemainsSite site, Random random)
        {
            foreach (Plot plot in site.Layout.Plots.Where(plot => plot.HasBuilding))
            {
                IReadOnlyList<GroundPose> ridge = site.RidgeOf(plot);
                if (ridge.Count == 0)
                {
                    continue;
                }

                bool runsEast = ridge.Max(point => point.X) - ridge.Min(point => point.X) >= ridge.Max(point => point.Z) - ridge.Min(point => point.Z);
                foreach (GroundPose point in ridge.Where(point => random.NextDouble() < group.ChancePerSpot))
                {
                    float yaw = (runsEast ? 0f : QuarterTurnDegrees) + (random.Next(2) * HalfTurnDegrees);
                    yield return new GroundPose(point.X, point.Z, yaw).RaisedTo(point.HeightMetres);
                }
            }
        }

        private static IEnumerable<GroundPose> CanalBanks(RemainsGroup group, RemainsSite site, Random random)
        {
            if (!(site.Canal is GroundRect water))
            {
                yield break;
            }

            for (float x = water.MinX; x < water.MaxX; x += site.Layout.CellSize)
            {
                foreach (bool isSouth in new[] { true, false })
                {
                    if (random.NextDouble() < group.ChancePerSpot)
                    {
                        float z = isSouth ? water.MinZ + group.OffsetMetres : water.MaxZ - group.OffsetMetres;
                        yield return new GroundPose(x, z, Between(random, 0f, FullTurnDegrees));
                    }
                }
            }
        }

        // Fountains and markets stand in the middle of theirs, and nothing floats on the water.
        private static bool IsOpenGround(Plot plot)
        {
            return !plot.HasBuilding && plot.Use != PlotUse.Water && plot.Use != PlotUse.Fountain && plot.Use != PlotUse.Market;
        }

        private static Facing Opposite(Facing side)
        {
            switch (side)
            {
                case Facing.North:
                    return Facing.South;
                case Facing.East:
                    return Facing.West;
                case Facing.South:
                    return Facing.North;
                default:
                    return Facing.East;
            }
        }

        private static GridPosition Beside(GridPosition cell, GridPosition step, int cells)
        {
            return new GridPosition(cell.X + (step.X * cells), cell.Y + (step.Y * cells));
        }

        private static float Between(Random random, float low, float high)
        {
            return low + ((float)random.NextDouble() * (high - low));
        }
    }
}
