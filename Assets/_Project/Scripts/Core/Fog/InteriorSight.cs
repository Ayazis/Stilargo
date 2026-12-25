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

        private readonly SightWall[][] _sightWalls;
        private readonly GridRect[][] _sightFurniture;
        // The wall that stopped the last line on each floor.
        private readonly int[] _lastInTheWay;
        private StoreyWalls[] _soundWalls;
        private HouseHoles _holes = new HouseHoles();
        private IDoorways _doorways = new OpenDoorways();

        public InteriorSight(InteriorLayout layout, StartHouseSettings settings, WorldPoint origin)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Origin = origin;
            _sightWalls = layout.Floors.Select(floor => floor.Walls.Where(MayBlock).Select(wall => new SightWall(wall)).ToArray()).ToArray();
            _sightFurniture = layout.Floors.Select(floor => floor.Furniture.Where(piece => piece.BlocksSight).Select(piece => piece.Area).ToArray()).ToArray();
            _lastInTheWay = new int[layout.Floors.Count];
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
            if (IsBeside(from, to) || !Meets(from, to))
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

            return IsClearOn(level, Local(from), Local(to));
        }

        /// <summary>
        /// What a sound meets between two points on the storey of the one that is inside: walls stop it, shut doors and
        /// windows muffle it. It passes over furniture.
        /// </summary>
        public SoundBarrier SoundBarrierBetween(WorldPoint from, WorldPoint to)
        {
            if (IsBeside(from, to) || !Meets(from, to))
            {
                return SoundBarrier.None;
            }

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

        // Both points lie past the same side of the house, so nothing of it is between them.
        private bool IsBeside(WorldPoint from, WorldPoint to)
        {
            return Math.Max(from.X, to.X) < Origin.X || Math.Min(from.X, to.X) > Origin.X + Width
                || Math.Max(from.Z, to.Z) < Origin.Z || Math.Min(from.Z, to.Z) > Origin.Z + Depth;
        }

        // Most lines outdoors pass by the house; this spares them the check against every wall.
        private bool Meets(WorldPoint from, WorldPoint to)
        {
            Vector2 start = Local(from);
            Vector2 delta = Local(to) - start;
            var x = Interval(-start.X, Layout.WidthCells - start.X, delta.X);
            var y = Interval(-start.Y, Layout.DepthCells - start.Y, delta.Y);
            return Math.Max(0f, Math.Max(x.enter, y.enter)) <= Math.Min(1f, Math.Min(x.leave, y.leave));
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
                && IsClearOn(upper, high, crossing)
                && IsClearOn(upper - 1, crossing, low);
        }

        private Vector2 Local(WorldPoint point)
        {
            return new Vector2((point.X - Origin.X) / CellSize, (point.Z - Origin.Z) / CellSize);
        }

        // A window never blocks; a doorway only does while its door is shut.
        private static bool MayBlock(WallPiece wall)
        {
            return wall.BlocksSight || wall.Kind == WallPieceKind.Door;
        }

        // The fog asks this tens of thousands of times per refresh, so it runs over plain arrays and only looks a door
        // or a hole up once the line really crosses that wall. Lines to neighbouring points mostly end at the same wall, so
        // that one is tried first.
        private bool IsClearOn(int floor, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            SightWall[] walls = _sightWalls[floor];
            if (walls.Length > 0 && IsInTheWay(walls[_lastInTheWay[floor]], start, delta))
            {
                return false;
            }

            for (int i = 0; i < walls.Length; i++)
            {
                if (IsInTheWay(walls[i], start, delta))
                {
                    _lastInTheWay[floor] = i;
                    return false;
                }
            }

            GridRect[] furniture = _sightFurniture[floor];
            for (int i = 0; i < furniture.Length; i++)
            {
                if (PassesThrough(furniture[i], start, end))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsInTheWay(in SightWall wall, Vector2 start, Vector2 delta)
        {
            return wall.Crosses(start, delta, out float along) && Blocks(wall.Piece) && !IsHoleAt(wall.Piece, along);
        }

        private bool Blocks(WallPiece wall)
        {
            return wall.BlocksSight || _doorways.IsShut(wall);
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

        /// <summary>One wall with its line as plain numbers, in layout cells.</summary>
        private readonly struct SightWall
        {
            private readonly bool _isAlongX;
            private readonly float _startX;
            private readonly float _startY;
            private readonly float _length;

            public SightWall(WallPiece piece)
            {
                Piece = piece;
                _isAlongX = piece.Line.Axis == WallAxis.AlongX;
                _startX = piece.Line.Start.X;
                _startY = piece.Line.Start.Y;
                _length = piece.Line.Length;
            }

            public WallPiece Piece { get; }

            /// <param name="along">How far along the wall the line crosses it.</param>
            public bool Crosses(Vector2 start, Vector2 delta, out float along)
            {
                along = 0f;
                float across = _isAlongX ? delta.Y : delta.X;
                if (across == 0f)
                {
                    return false;
                }

                float fraction = (_isAlongX ? _startY - start.Y : _startX - start.X) / across;
                if (fraction <= 0f || fraction >= 1f)
                {
                    return false;
                }

                along = _isAlongX ? start.X - _startX + (delta.X * fraction) : start.Y - _startY + (delta.Y * fraction);
                return along >= 0f && along <= _length;
            }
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
