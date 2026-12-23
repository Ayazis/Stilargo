using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Sound;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// Traces a sight line against the actual wall edges and furniture footprints, through the holes in walls and, between
    /// two storeys, through the holes in the floor.
    /// </summary>
    public sealed class InteriorSight
    {
        private readonly StartHouseSettings _settings;
        // Between the eyes of one and the body of the other, so two people see each other or neither does.
        private const float SightHeightMetres = 1.3f;

        // Large sounds spread over coarse cells; a hole must not fall between their middles.
        private const float SoundHoleMarginCells = 0.75f;

        private StoreyWalls[] _soundWalls;
        private HouseHoles _holes = new HouseHoles();
        private IDoorways _doorways = new OpenDoorways();

        public InteriorSight(InteriorLayout layout, StartHouseSettings settings, WorldPoint origin)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Origin = origin;
            _soundWalls = SoundWalls();
        }

        /// <summary>Shut doors block sight like walls, and muffle sound.</summary>
        public InteriorSight WithDoors(IDoorways doorways)
        {
            _doorways = doorways ?? throw new ArgumentNullException(nameof(doorways));
            return this;
        }

        /// <summary>Holes let sight and sound through.</summary>
        public InteriorSight WithHoles(HouseHoles holes)
        {
            _holes = holes ?? throw new ArgumentNullException(nameof(holes));
            _soundWalls = SoundWalls();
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
                return IsClearThroughFloor(from, to);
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

        /// <summary>Whether stairs or a hole open the floor or ceiling at <paramref name="point"/> to the storey next to it.</summary>
        public bool IsOpenTo(WorldPoint point, int otherStorey)
        {
            int storey = FloorAt(point);
            StairFlight stairs = Layout.Floors[Math.Min(storey, otherStorey)].StairsUp;
            Vector2 local = Local(point);
            return (stairs != null && stairs.Area.Contains(CellAt(point)))
                || HasFloorHole(Math.Max(storey, otherStorey), local, SoundHoleMarginCells);
        }

        /// <summary>
        /// The parts of another storey, in layout cells, that can be seen from <paramref name="source"/> through the holes
        /// in the floor between them. Walls and furniture may still be in the way.
        /// </summary>
        public IEnumerable<FloorArea> SeenThroughFloor(WorldPoint source, int otherStorey)
        {
            int storey = FloorAt(source);
            if (Math.Abs(storey - otherStorey) != 1)
            {
                return Array.Empty<FloorArea>();
            }

            // The hole lies at this share of the way, so what is seen is the hole blown up from the source by its inverse.
            float share = storey > otherStorey ? ShareAboveFloor : 1f - ShareAboveFloor;
            Vector2 eye = Local(source);
            return _holes.InFloor(Math.Max(storey, otherStorey)).Select(hole => new FloorArea(
                (eye.X + ((hole.West - eye.X) / share), eye.Y + ((hole.South - eye.Y) / share)),
                (eye.X + ((hole.East - eye.X) / share), eye.Y + ((hole.North - eye.Y) / share))));
        }

        private float ShareAboveFloor => SightHeightMetres / StoreyHeight;

        private StoreyWalls[] SoundWalls()
        {
            return Layout.Floors.Select(floor => new StoreyWalls(floor.Walls, _holes)).ToArray();
        }

        private bool HasFloorHole(int floor, Vector2 at, float margin)
        {
            IReadOnlyList<FloorArea> holes = _holes.InFloor(floor);
            for (int i = 0; i < holes.Count; i++)
            {
                if (holes[i].Holds(at.X, at.Y, margin))
                {
                    return true;
                }
            }

            return false;
        }

        // Down or up through a hole: on each storey only the walls on its own part of the way count.
        private bool IsClearThroughFloor(WorldPoint from, WorldPoint to)
        {
            (WorldPoint above, WorldPoint below) = FloorAt(from) > FloorAt(to) ? (from, to) : (to, from);
            int upper = FloorAt(above);
            if (upper - FloorAt(below) != 1)
            {
                return false;
            }

            Vector2 high = Local(above);
            Vector2 low = Local(below);
            Vector2 crossing = Vector2.Lerp(high, low, ShareAboveFloor);
            return HasFloorHole(upper, crossing, 0f)
                && IsClearOn(Layout.Floors[upper], high, crossing)
                && IsClearOn(Layout.Floors[upper - 1], crossing, low);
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
                if ((wall.BlocksSight || _doorways.IsShut(wall)) && Crosses(wall.Line, start, delta, out float along) && !IsHoleAt(wall, along))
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

        private bool IsHoleAt(WallPiece wall, float along)
        {
            IReadOnlyList<WallHole> holes = _holes.In(wall);
            for (int i = 0; i < holes.Count; i++)
            {
                if (holes[i].IsSeeThrough && holes[i].Holds(along))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Crosses(WallLine wall, Vector2 start, Vector2 delta, out float along)
        {
            along = 0f;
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

            along = horizontal ? start.X - wall.Start.X + delta.X * fraction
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
