using System;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Sound;

namespace Stilargo.Core.Fog
{
    /// <summary>Traces a sight line against the actual wall edges and furniture footprints on one storey.</summary>
    public sealed class InteriorSight
    {
        private readonly StartHouseSettings _settings;
        private readonly StoreyWalls[] _soundWalls;
        private IDoorways _doorways = new OpenDoorways();

        public InteriorSight(InteriorLayout layout, StartHouseSettings settings, WorldPoint origin)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Origin = origin;
            _soundWalls = layout.Floors.Select(floor => new StoreyWalls(floor.Walls)).ToArray();
        }

        /// <summary>Shut doors block sight like walls, and muffle sound.</summary>
        public InteriorSight WithDoors(IDoorways doorways)
        {
            _doorways = doorways ?? throw new ArgumentNullException(nameof(doorways));
            return this;
        }

        public WorldPoint Origin { get; }
        public InteriorLayout Layout { get; }
        public float CellSize => _settings.CellMetres;
        public float StoreyHeight => _settings.StoreyHeightMetres;
        public float Width => Layout.WidthCells * CellSize;
        public float Depth => Layout.DepthCells * CellSize;

        public bool Contains(WorldPoint point)
        {
            return point.X >= Origin.X && point.X < Origin.X + Width
                && point.Z >= Origin.Z && point.Z < Origin.Z + Depth;
        }

        public int FloorAt(WorldPoint point)
        {
            return CutawayView.FloorAt(point.Y - Origin.Y, _settings.StoreyHeightMetres, Layout.Floors.Count);
        }

        public GridPosition CellAt(WorldPoint point)
        {
            Vector2 local = Local(point);
            return new GridPosition((int)MathF.Floor(local.X), (int)MathF.Floor(local.Y));
        }

        public bool IsClear(WorldPoint from, WorldPoint to)
        {
            if (Math.Max(from.X, to.X) < Origin.X || Math.Min(from.X, to.X) > Origin.X + Width
                || Math.Max(from.Z, to.Z) < Origin.Z || Math.Min(from.Z, to.Z) > Origin.Z + Depth)
            {
                return true;
            }

            bool fromInside = Contains(from);
            bool toInside = Contains(to);
            int level = fromInside ? FloorAt(from) : FloorAt(to);
            if (fromInside && toInside && level != FloorAt(to))
            {
                return false;
            }

            return IsClearOn(Layout.Floors[level], Local(from), Local(to));
        }

        /// <summary>
        /// What a sound meets between two points on the storey of the one that is inside: walls stop it, shut doors and
        /// windows muffle it. It passes over furniture.
        /// </summary>
        public SoundBarrier SoundBarrierBetween(WorldPoint from, WorldPoint to)
        {
            StoreyWalls walls = _soundWalls[Contains(from) ? FloorAt(from) : FloorAt(to)];
            return walls.Between(Local(from), Local(to), _doorways);
        }

        /// <summary>Whether a flight of stairs opens the floor or ceiling at <paramref name="point"/> to the storey next to it.</summary>
        public bool IsStairwell(WorldPoint point, int otherStorey)
        {
            StairFlight stairs = Layout.Floors[Math.Min(FloorAt(point), otherStorey)].StairsUp;
            return stairs != null && stairs.Area.Contains(CellAt(point));
        }

        private Vector2 Local(WorldPoint point)
        {
            return new Vector2((point.X - Origin.X) / CellSize, (point.Z - Origin.Z) / CellSize);
        }

        private bool IsClearOn(FloorLayout floor, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            foreach (WallPiece wall in floor.Walls)
            {
                if ((wall.BlocksSight || _doorways.IsShut(wall)) && Crosses(wall.Line, start, delta))
                {
                    return false;
                }
            }

            foreach (FurniturePiece piece in floor.Furniture)
            {
                if (piece.BlocksSight && PassesThrough(piece.Area, start, end))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Crosses(WallLine wall, Vector2 start, Vector2 delta)
        {
            bool horizontal = wall.Axis == WallAxis.AlongX;
            float across = horizontal ? delta.Y : delta.X;
            if (across == 0f)
            {
                return false;
            }

            float distance = horizontal ? wall.Start.Y - start.Y : wall.Start.X - start.X;
            float fraction = distance / across;
            if (fraction <= 0f || fraction >= 1f)
            {
                return false;
            }

            float along = horizontal ? start.X - wall.Start.X + delta.X * fraction
                : start.Y - wall.Start.Y + delta.Y * fraction;
            return along >= 0f && along <= wall.Length;
        }

        // A cupboard itself is visible. Only a ray that enters and exits its footprint is blocked.
        private static bool PassesThrough(GridRect area, Vector2 start, Vector2 end)
        {
            if (end.X >= area.Min.X && end.X < area.XMax && end.Y >= area.Min.Y && end.Y < area.YMax)
            {
                return false;
            }

            Vector2 delta = end - start;
            var x = Interval(area.Min.X - start.X, area.XMax - start.X, delta.X);
            var y = Interval(area.Min.Y - start.Y, area.YMax - start.Y, delta.Y);
            return Math.Max(0f, Math.Max(x.enter, y.enter)) < Math.Min(1f, Math.Min(x.leave, y.leave));
        }

        private static (float enter, float leave) Interval(float low, float high, float delta)
        {
            if (delta == 0f)
            {
                return low <= 0f && high >= 0f ? (0f, 1f) : (1f, 0f);
            }

            return delta > 0f ? (low / delta, high / delta) : (high / delta, low / delta);
        }
    }
}
