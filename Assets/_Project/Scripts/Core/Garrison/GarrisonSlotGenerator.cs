using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;

namespace Stilargo.Core.Garrison
{
    /// <summary>
    /// Turns the city's plots into enterable buildings. Only plots touching a road get one, because units
    /// enter from the street. Windows go on every wall that looks out over open ground (one row per storey, at floor
    /// level, just outside the wall); a stretch of wall against a neighbouring building gets none, since it has no view.
    /// Roof slots are spread in a grid over the roof top, or over the top of the bell tower when the building has one.
    /// Parks and water hold no building, so they get none.
    /// </summary>
    public sealed class GarrisonSlotGenerator
    {
        private const float HalfStep = 0.5f;

        private readonly GarrisonLayoutSettings _settings;

        public GarrisonSlotGenerator(GarrisonLayoutSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public IReadOnlyList<GarrisonBuilding> Generate(CityLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            HashSet<GridPosition> builtCells = BuiltCellsOf(layout);
            List<GarrisonBuilding> buildings = new List<GarrisonBuilding>();
            foreach (Plot plot in layout.Plots.Where(candidate => candidate.HasBuilding))
            {
                IReadOnlyList<PlotFacade> facades = PlotFacade.AllOf(plot.Area, layout.CellSize);
                List<PlotFacade> roadFacades = facades.Where(facade => facade.FacesRoad(layout)).ToList();
                if (roadFacades.Count == 0)
                {
                    continue;
                }

                List<GarrisonSlot> slots = CreateRoofSlots(RoofOf(plot), layout.CellSize, roadFacades[0].Outward).ToList();
                slots.AddRange(CreateWindowSlots(plot, facades, builtCells));
                buildings.Add(new GarrisonBuilding(plot, slots, FindEntrance(roadFacades, layout)));
            }

            return buildings;
        }

        private static HashSet<GridPosition> BuiltCellsOf(CityLayout layout)
        {
            var cells = new HashSet<GridPosition>();
            foreach (Plot plot in layout.Plots.Where(candidate => candidate.HasBuilding))
            {
                for (int x = plot.Area.Min.X; x < plot.Area.XMax; x++)
                {
                    for (int y = plot.Area.Min.Y; y < plot.Area.YMax; y++)
                    {
                        cells.Add(new GridPosition(x, y));
                    }
                }
            }

            return cells;
        }

        // Storey by storey, so the first windows handed out are the ground floor all round the building.
        private IEnumerable<GarrisonSlot> CreateWindowSlots(Plot plot, IReadOnlyList<PlotFacade> facades, HashSet<GridPosition> builtCells)
        {
            for (int storey = 0; storey < plot.Storeys; storey++)
            {
                foreach (PlotFacade facade in facades)
                {
                    foreach (GarrisonSlot slot in CreateWindowSlots(facade, storey, builtCells))
                    {
                        yield return slot;
                    }
                }
            }
        }

        private IEnumerable<GarrisonSlot> CreateWindowSlots(PlotFacade facade, int storey, HashSet<GridPosition> builtCells)
        {
            int count = _settings.WindowsPerFacadePerStorey;
            Vector3 lift = Vector3.UnitY * (storey * _settings.StoreyHeightMetres);
            Vector3 push = facade.Outward * _settings.WindowOffsetMetres;
            for (int index = 0; index < count; index++)
            {
                float along = (index + HalfStep) / count;
                if (!LooksOutOverOpenGround(facade, along, builtCells))
                {
                    continue;
                }

                Vector3 position = Vector3.Lerp(facade.Start, facade.End, along) + push + lift;
                yield return new GarrisonSlot(GarrisonSlotKind.Window, storey, new GarrisonSlotPose(position, facade.Outward));
            }
        }

        // The cell just outside the wall at this point along it; another building there would block the view.
        private static bool LooksOutOverOpenGround(PlotFacade facade, float along, HashSet<GridPosition> builtCells)
        {
            IReadOnlyList<GridPosition> outside = facade.AdjacentCells;
            int cell = Math.Min(outside.Count - 1, (int)(along * outside.Count));
            return !builtCells.Contains(outside[cell]);
        }

        private static RoofTop RoofOf(Plot plot)
        {
            return plot.HasTower ? new RoofTop(BellTower.AreaOf(plot), plot.TowerStoreys) : new RoofTop(plot.Area, plot.Storeys);
        }

        private IEnumerable<GarrisonSlot> CreateRoofSlots(RoofTop roof, float cellSize, Vector3 facing)
        {
            int count = _settings.RoofSlotCount;
            if (count == 0)
            {
                yield break;
            }

            int columns = (int)Math.Ceiling(Math.Sqrt(count));
            int rows = (int)Math.Ceiling(count / (double)columns);
            float roofHeight = roof.Storeys * _settings.StoreyHeightMetres;
            float west = roof.Area.Min.X * cellSize;
            float south = roof.Area.Min.Y * cellSize;
            float width = roof.Area.Width * cellSize;
            float depth = roof.Area.Height * cellSize;
            for (int index = 0; index < count; index++)
            {
                float x = west + (width * ((index % columns) + HalfStep) / columns);
                float z = south + (depth * ((index / columns) + HalfStep) / rows);
                GarrisonSlotPose pose = new GarrisonSlotPose(new Vector3(x, roofHeight, z), facing);
                yield return new GarrisonSlot(GarrisonSlotKind.Roof, roof.Storeys, pose);
            }
        }

        private static Vector3 FindEntrance(IReadOnlyList<PlotFacade> roadFacades, CityLayout layout)
        {
            GridPosition cell = roadFacades.SelectMany(facade => facade.AdjacentCells).First(layout.IsRoad);
            return new Vector3((cell.X + HalfStep) * layout.CellSize, 0f, (cell.Y + HalfStep) * layout.CellSize);
        }
    }
}
