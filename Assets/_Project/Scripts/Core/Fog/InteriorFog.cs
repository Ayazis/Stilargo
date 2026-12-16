using System;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Fog
{
    /// <summary>Separate fine-grid exploration for each storey. The city fog still owns all outdoor terrain.</summary>
    public sealed class InteriorFog
    {
        private const float HalfCell = 0.5f;
        private readonly VisibilityState[][] _states;
        private WorldPoint? _openingPoint;

        public InteriorFog(InteriorSight sight)
        {
            Sight = sight ?? throw new ArgumentNullException(nameof(sight));
            _states = new VisibilityState[sight.Layout.Floors.Count][];
            for (int level = 0; level < _states.Length; level++)
            {
                _states[level] = new VisibilityState[Width * Depth];
            }
        }

        public InteriorSight Sight { get; }
        public int Width => Sight.Layout.WidthCells;
        public int Depth => Sight.Layout.DepthCells;

        // Start with just the room. Once the survivor steps away, normal sight through openings takes over.
        public void StartInRoom(WorldPoint position)
        {
            _openingPoint = position;
        }

        public VisibilityState StateAt(WorldPoint point)
        {
            GridPosition cell = Sight.CellAt(point);
            return _states[Sight.FloorAt(point)][cell.Y * Width + cell.X];
        }

        public void CopyFloorTo(int floor, VisibilityState[] destination)
        {
            _states[floor].CopyTo(destination, 0);
        }

        public void BeginRefresh()
        {
            foreach (VisibilityState[] floor in _states)
            {
                for (int i = 0; i < floor.Length; i++)
                {
                    if (floor[i] == VisibilityState.Visible)
                    {
                        floor[i] = VisibilityState.Explored;
                    }
                }
            }
        }

        /// <summary>Returns whether this source can also reveal the streets.</summary>
        public bool Reveal(WorldPoint source, float range, Func<WorldPoint, bool> cityAllows)
        {
            WorldPoint corner = Sight.Origin;
            if (source.X + range < corner.X || source.X - range > corner.X + Sight.Width
                || source.Z + range < corner.Z || source.Z - range > corner.Z + Sight.Depth)
            {
                return true;
            }

            bool inside = Sight.Contains(source);
            int floor = inside ? Sight.FloorAt(source) : 0;
            bool opening = inside && IsOpening(source);
            GridRect room = Sight.Layout.StartRoom.Area;
            for (int y = 0; y < Depth; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (opening && !room.Contains(new GridPosition(x, y)))
                    {
                        continue;
                    }

                    float worldX = corner.X + (x + HalfCell) * Sight.CellSize;
                    float worldZ = corner.Z + (y + HalfCell) * Sight.CellSize;
                    var target = new WorldPoint(worldX, inside ? source.Y : corner.Y, worldZ);
                    if (DistanceSquared(source, target) <= range * range
                        && (inside || cityAllows(target)) && Sight.IsClear(source, target))
                    {
                        _states[floor][y * Width + x] = VisibilityState.Visible;
                    }
                }
            }

            return !opening;
        }

        private bool IsOpening(WorldPoint source)
        {
            if (!_openingPoint.HasValue)
            {
                return false;
            }

            if (Sight.FloorAt(source) == 0 && DistanceSquared(source, _openingPoint.Value) <= Sight.CellSize * Sight.CellSize)
            {
                return true;
            }

            _openingPoint = null;
            return false;
        }

        private static float DistanceSquared(WorldPoint a, WorldPoint b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return dx * dx + dz * dz;
        }
    }
}
