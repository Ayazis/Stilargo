using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City.Ground;
using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>
    /// Decides where trees came up by themselves in a century: young woods with glades on open plots, along the edges of
    /// squares, and here and there on one side of a street. Lamps, doors, junctions and the soldiers' entries stay clear.
    /// The same town and seed always give the same woods.
    /// </summary>
    public sealed class WoodlandPlanner
    {
        private const float Half = 0.5f;
        private const float FullTurnDegrees = 360f;
        private const int SeedOffset = 40487;
        private const int StandSeedOffset = 15013;

        // Trees of a kind stand together: a birch grove here, ashes there, an old plane's seedling between them.
        private const float StandSizeMetres = 20f;
        private const float BirchStandsBelow = 0.45f;
        private const float AshStandsBelow = 0.85f;
        private const double OtherFormChance = 0.35;

        private const float JitterShare = 0.7f;
        private const float OverhangMetres = 1.5f;

        // Crowns of neighbours grow into each other a little.
        private const float CrownTouchShare = 0.75f;
        private const float StreetTreeFromWallMetres = 1.4f;
        private const int LinePrime = 31;

        private static readonly PlotUse[] WoodedUses =
        {
            PlotUse.Park, PlotUse.Meadow, PlotUse.Field, PlotUse.Orchard, PlotUse.Garden, PlotUse.Yard, PlotUse.Plaza
        };

        // The camera looks north, so a tree on a street's far side covers a wall and leaves the street itself in view.
        private static readonly (GridPosition Step, Facing WallFaces)[] TreeSides =
        {
            (new GridPosition(0, 1), Facing.South),
            (new GridPosition(1, 0), Facing.West),
        };

        private readonly WoodlandSettings _settings;

        public WoodlandPlanner(WoodlandSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public IReadOnlyList<TreeSpot> Plan(WoodlandSite site, int seed)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            var trees = new List<TreeSpot>();
            if (!_settings.IsEnabled)
            {
                return trees;
            }

            // Street trees first: there are few places for them, and a wood can give way.
            AddStreetTrees(site, new Random(seed + SeedOffset), trees);
            var glades = new ValueNoise(seed, _settings.GladeSizeMetres);
            var stands = new ValueNoise(seed + StandSeedOffset, StandSizeMetres);
            foreach (Plot plot in site.Layout.Plots.Where(plot => WoodedUses.Contains(plot.Use)))
            {
                var random = new Random(HashCodeOf(plot, seed));
                AddWood(site, AreaOf(plot, site.Layout.CellSize), plot.Use, (glades, stands), random, trees);
            }

            return trees;
        }

        private void AddWood(WoodlandSite site, GroundRect area, PlotUse use, (ValueNoise Glades, ValueNoise Stands) noise, Random random, List<TreeSpot> trees)
        {
            float room = (area.Width * area.Depth * _settings.MaxCrownShare)
                - site.StandingTrees.Concat(trees.Select(tree => tree.Crown)).Where(crown => area.Contains(crown.Foot.X, crown.Foot.Z)).Sum(crown => crown.SquareMetres);
            foreach (GroundPose foot in Spots(area, random).Where(foot => noise.Glades.At(foot.X, foot.Z) >= _settings.GladeShare))
            {
                if (use == PlotUse.Plaza && ToEdge(foot, area) > _settings.SquareEdgeMetres)
                {
                    continue;
                }

                WildTree wanted = TreeOf(noise.Stands.At(foot.X, foot.Z), random);
                foreach (WildTree tree in new[] { wanted, WildTree.Birch })
                {
                    var crown = new Crown(foot, CrownSizes.RadiusMetres(tree));
                    bool fits = crown.SquareMetres <= room && ToEdge(foot, area) >= crown.RadiusMetres - OverhangMetres;
                    if (fits && IsClear(crown, site, trees))
                    {
                        trees.Add(new TreeSpot(tree, crown));
                        room -= crown.SquareMetres;
                        break;
                    }
                }
            }
        }

        // Birches only: their crowns are narrow enough to leave the way past them open.
        private void AddStreetTrees(WoodlandSite site, Random random, List<TreeSpot> trees)
        {
            CityLayout layout = site.Layout;
            int spacing = Math.Max(1, (int)Math.Round(_settings.StreetTreeSpacingMetres / layout.CellSize));
            int junction = (int)Math.Ceiling(_settings.JunctionClearanceMetres / layout.CellSize);
            foreach (GridPosition cell in layout.RoadCells())
            {
                foreach ((GridPosition step, Facing wallFaces) in TreeSides)
                {
                    int along = (cell.X * step.Y) + (cell.Y * step.X);
                    int line = (cell.X * step.X) + (cell.Y * step.Y);
                    if ((along + (line * LinePrime)) % spacing != 0 || !IsStraightEdge(site, cell, step, junction))
                    {
                        continue;
                    }

                    float wall = site.Ground.WallPastPlot(site.Ground.PlotAt(Beside(cell, step, 1)), wallFaces);
                    float fromCentre = (layout.CellSize * Half) - wall - StreetTreeFromWallMetres;
                    var foot = new GroundPose(
                        ((cell.X + Half) * layout.CellSize) + (step.X * fromCentre),
                        ((cell.Y + Half) * layout.CellSize) + (step.Y * fromCentre),
                        AnyYaw(random));
                    var crown = new Crown(foot, CrownSizes.RadiusMetres(WildTree.Birch));
                    if (IsClear(crown, site, trees))
                    {
                        trees.Add(new TreeSpot(WildTree.Birch, crown));
                    }
                }
            }
        }

        // The edge of a street at least three cells wide, going on past the junction clearance both ways, not along water.
        private static bool IsStraightEdge(WoodlandSite site, GridPosition cell, GridPosition step, int reach)
        {
            CityLayout layout = site.Layout;
            var alongStep = new GridPosition(step.Y, step.X);
            for (int cells = -reach; cells <= reach; cells++)
            {
                GridPosition here = Beside(cell, alongStep, cells);
                Plot beside = site.Ground.PlotAt(Beside(here, step, 1));
                bool isEdge = layout.IsRoad(here) && layout.IsRoad(Beside(here, step, -1)) && layout.IsRoad(Beside(here, step, -2));
                if (!isEdge || beside == null || beside.Use == PlotUse.Water)
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsClear(Crown crown, WoodlandSite site, IEnumerable<TreeSpot> trees)
        {
            GroundPose foot = crown.Foot;
            return site.Lamps.All(lamp => foot.DistanceTo(lamp) >= crown.RadiusMetres + _settings.LampClearanceMetres)
                && site.Doors.All(door => foot.DistanceTo(door) >= _settings.DoorClearanceMetres)
                && site.Ground.KeptClear.All(area => foot.DistanceTo(area) >= _settings.EntryClearanceMetres)
                && site.StandingTrees.All(other => HasRoomBeside(crown, other))
                && trees.All(other => HasRoomBeside(crown, other.Crown));
        }

        private static bool HasRoomBeside(Crown crown, Crown other)
        {
            return crown.Foot.DistanceTo(other.Foot) >= (crown.RadiusMetres + other.RadiusMetres) * CrownTouchShare;
        }

        private static WildTree TreeOf(float stand, Random random)
        {
            bool isOtherForm = random.NextDouble() < OtherFormChance;
            if (stand < BirchStandsBelow)
            {
                return isOtherForm ? WildTree.BirchGroup : WildTree.Birch;
            }

            if (stand < AshStandsBelow)
            {
                return isOtherForm ? WildTree.AshForked : WildTree.AshTall;
            }

            return WildTree.Plane;
        }

        // Shuffled, so a full plot is thinned evenly instead of from one corner.
        private IEnumerable<GroundPose> Spots(GroundRect area, Random random)
        {
            float spacing = _settings.TreeSpacingMetres;
            int columns = Math.Max(1, (int)(area.Width / spacing));
            int rows = Math.Max(1, (int)(area.Depth / spacing));
            var spots = new List<GroundPose>();
            for (int index = 0; index < columns * rows; index++)
            {
                float x = area.MinX + (area.Width * ((index % columns) + Jittered(random)) / columns);
                float z = area.MinZ + (area.Depth * ((index / columns) + Jittered(random)) / rows);
                spots.Add(new GroundPose(x, z, AnyYaw(random)));
            }

            return spots.OrderBy(_ => random.Next()).ToList();
        }

        private static float Jittered(Random random)
        {
            return Half + (((float)random.NextDouble() - Half) * JitterShare);
        }

        private static float AnyYaw(Random random)
        {
            return (float)random.NextDouble() * FullTurnDegrees;
        }

        private static float ToEdge(GroundPose foot, GroundRect area)
        {
            return Math.Min(Math.Min(foot.X - area.MinX, area.MaxX - foot.X), Math.Min(foot.Z - area.MinZ, area.MaxZ - foot.Z));
        }

        private static GroundRect AreaOf(Plot plot, float cellSize)
        {
            GridRect area = plot.Area;
            return new GroundRect(area.Min.X * cellSize, area.Min.Y * cellSize, area.XMax * cellSize, area.YMax * cellSize);
        }

        // Not GetHashCode, which differs from run to run.
        private static int HashCodeOf(Plot plot, int seed)
        {
            unchecked
            {
                return (((seed * LinePrime) + plot.Area.Min.X) * SeedOffset) + plot.Area.Min.Y;
            }
        }

        private static GridPosition Beside(GridPosition cell, GridPosition step, int cells)
        {
            return new GridPosition(cell.X + (step.X * cells), cell.Y + (step.Y * cells));
        }
    }
}
